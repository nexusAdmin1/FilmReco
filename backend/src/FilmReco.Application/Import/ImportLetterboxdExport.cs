using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Import;

/// <summary>Bilan d'un import. Pour un réimport, les compteurs « Newly… » disent ce qui a changé depuis la dernière fois.</summary>
public sealed record ImportSummary(
    int FilmsInExport,
    int NewFilms,
    int UpdatedFilms,
    int NewlyWatched,
    int NewRatings,
    int AddedToWatchlist,
    int RemovedFromWatchlist,
    bool IsFirstImport);

/// <summary>
/// Importe un export Letterboxd : fusionne vus / notes / journal / watchlist dans la bibliothèque,
/// puis lance le rapprochement TMDB en tâche de fond.
/// Un nouvel import complète la bibliothèque existante (les corrections manuelles sont conservées).
/// </summary>
public sealed class ImportLetterboxdExport(
    ILetterboxdSource source,
    IFilmRecoDb db,
    ICurrentUser currentUser,
    IMatchingQueue matchingQueue)
{
    public Task<ImportSummary> HandleAsync(Stream archive, CancellationToken cancellationToken) =>
        ImportForAsync(currentUser.Id, archive, cancellationToken);

    /// <summary>Importe dans la bibliothèque <paramref name="userId"/> (la mienne, ou celle d'un ami).</summary>
    public async Task<ImportSummary> ImportForAsync(UserId userId, Stream archive, CancellationToken cancellationToken)
    {
        var export = await source.ReadAsync(archive, cancellationToken);

        var existing = await db.LibraryEntries
            .Where(e => e.UserId == userId)
            .ToListAsync(cancellationToken);

        var byKey = existing.ToDictionary(e => Key(e.Title, e.Year));
        var before = existing.ToDictionary(e => e, e => (e.Watched, e.Rating, e.InWatchlist));
        var touched = new HashSet<LibraryEntry>();
        var created = 0;

        LibraryEntry GetOrCreate(string name, int? year, string? uri)
        {
            var key = Key(name, year);
            if (!byKey.TryGetValue(key, out var entry))
            {
                entry = new LibraryEntry(userId, name, year, uri);
                byKey[key] = entry;
                db.LibraryEntries.Add(entry);
                created++;
            }

            touched.Add(entry);
            return entry;
        }

        foreach (var w in export.Watched)
        {
            // La date de watched.csv est celle où le film a été ajouté aux vus : à défaut du journal, c'est la meilleure estimation.
            GetOrCreate(w.Name, w.Year, w.Uri).MarkWatched(w.Date);
        }

        foreach (var d in export.Diary)
        {
            GetOrCreate(d.Name, d.Year, null).MarkWatched(d.WatchedDate);
        }

        foreach (var r in export.Ratings)
        {
            GetOrCreate(r.Name, r.Year, r.Uri).Rate(r.Rating);
        }

        var inWatchlist = new HashSet<LibraryEntry>();
        foreach (var w in export.Watchlist)
        {
            var entry = GetOrCreate(w.Name, w.Year, w.Uri);
            entry.AddToWatchlist();
            inWatchlist.Add(entry);
        }

        // Un film retiré de la watchlist sur Letterboxd (souvent parce qu'il a été vu) en sort ici aussi.
        var removedFromWatchlist = 0;
        if (export.HasWatchlist)
        {
            foreach (var entry in existing.Where(e => e.InWatchlist && !inWatchlist.Contains(e)))
            {
                entry.RemoveFromWatchlist();
                removedFromWatchlist++;
            }
        }

        if (touched.Count == 0)
        {
            throw new InvalidInputException("L'export ne contient aucun film.");
        }

        await db.SaveChangesAsync(cancellationToken);
        matchingQueue.Enqueue(userId);

        var all = byKey.Values.ToList();
        (bool Watched, decimal? Rating, bool InWatchlist) Before(LibraryEntry e) => before.GetValueOrDefault(e);

        return new ImportSummary(
            touched.Count,
            created,
            touched.Count - created,
            NewlyWatched: all.Count(e => e.Watched && !Before(e).Watched),
            NewRatings: all.Count(e => e.Rating is not null && e.Rating != Before(e).Rating),
            AddedToWatchlist: all.Count(e => e.InWatchlist && !Before(e).InWatchlist),
            RemovedFromWatchlist: removedFromWatchlist,
            IsFirstImport: existing.Count == 0);
    }

    private static (string, int?) Key(string title, int? year) => (FilmMatcher.Normalize(title), year);
}
