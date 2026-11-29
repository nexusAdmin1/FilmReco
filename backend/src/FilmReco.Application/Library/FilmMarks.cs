using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Films;
using FilmReco.Application.Ranking;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Library;

/// <param name="Mark">toWatch, notInterested ou seen.</param>
/// <param name="Rating">Note de 0,5 à 5, seulement pour seen.</param>
public sealed record SetMarkRequest(string Mark, decimal? Rating);

/// <summary>« À voir », « Pas pour moi », « Déjà vu » : poser, changer ou retirer une marque.</summary>
public sealed class FilmMarks(IFilmRecoDb db, FilmCache filmCache, ICurrentUser currentUser, TimeProvider clock)
{
    public async Task SetAsync(int tmdbId, SetMarkRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var kind = MarkNames.Parse(request.Mark) ?? throw new InvalidInputException("Marque inconnue.");
        var id = ToId(tmdbId);

        // La fiche doit exister en base (clé étrangère) : on la récupère au besoin.
        _ = await filmCache.GetOrFetchAsync(id, cancellationToken) ?? throw new NotFoundException("Film introuvable.");

        var mark = await db.FilmMarks.FirstOrDefaultAsync(m => m.UserId == currentUser.Id && m.TmdbId == id, cancellationToken);
        try
        {
            if (mark is null)
            {
                db.FilmMarks.Add(new FilmMark(currentUser.Id, id, kind, request.Rating, clock.GetUtcNow()));
            }
            else
            {
                mark.Change(kind, request.Rating, clock.GetUtcNow());
            }
        }
        catch (ArgumentException ex)
        {
            throw new InvalidInputException(ex.Message.Split(" (Parameter", 2)[0]);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(int tmdbId, CancellationToken cancellationToken)
    {
        var id = ToId(tmdbId);
        var mark = await db.FilmMarks.FirstOrDefaultAsync(m => m.UserId == currentUser.Id && m.TmdbId == id, cancellationToken);
        if (mark is not null)
        {
            db.FilmMarks.Remove(mark);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static TmdbId ToId(int tmdbId) =>
        tmdbId > 0 ? new TmdbId(tmdbId) : throw new InvalidInputException("Identifiant de film invalide.");
}
