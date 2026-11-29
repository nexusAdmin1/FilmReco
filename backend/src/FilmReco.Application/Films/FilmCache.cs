using FilmReco.Application.Abstractions;
using FilmReco.Domain.Films;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Films;

/// <summary>
/// Fiches films : d'abord la base locale, sinon TMDB (et on garde la réponse en base).
/// </summary>
public sealed class FilmCache(IFilmRecoDb db, IFilmCatalog catalog)
{
    private const int MaxParallelCalls = 6;

    public async Task<Film?> GetOrFetchAsync(TmdbId id, CancellationToken cancellationToken)
    {
        var local = db.Films.Local.FirstOrDefault(f => f.Id == id)
            ?? await db.Films.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (local is not null)
        {
            return local;
        }

        var fetched = await catalog.GetDetailsAsync(id, cancellationToken);
        if (fetched is not null)
        {
            db.Films.Add(fetched);
        }

        return fetched;
    }

    /// <summary>
    /// Plusieurs fiches d'un coup : une requête en base, puis les manquantes en parallèle sur TMDB,
    /// enregistrées en base. Un film introuvable ou en erreur est simplement absent du résultat.
    /// </summary>
    public async Task<IReadOnlyDictionary<TmdbId, Film>> GetOrFetchManyAsync(IReadOnlyCollection<TmdbId> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToList();
        var found = await db.Films.Where(f => wanted.Contains(f.Id)).ToDictionaryAsync(f => f.Id, cancellationToken);

        var missing = wanted.Where(id => !found.ContainsKey(id)).ToList();
        if (missing.Count == 0)
        {
            return found;
        }

        var fetched = new List<Film>();
        await Parallel.ForEachAsync(
            missing,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelCalls, CancellationToken = cancellationToken },
            async (id, ct) =>
            {
                Film? film;
                try
                {
                    film = await catalog.GetDetailsAsync(id, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    film = null; // TMDB indisponible pour ce film : on fait sans.
                }

                if (film is not null)
                {
                    lock (fetched)
                    {
                        fetched.Add(film);
                    }
                }
            });

        foreach (var film in fetched)
        {
            found[film.Id] = film;
            db.Films.Add(film);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Une autre requête a enregistré la même fiche entre-temps : le cache est déjà à jour.
        }

        return found;
    }
}
