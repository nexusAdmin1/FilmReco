using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Films;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Library;

public sealed record UnmatchedEntry(Guid Id, string Title, int? Year, decimal? Rating, bool Watched, bool InWatchlist, string? LetterboxdUri);

/// <summary>Écran « films non reconnus » : liste, correction manuelle, mise à l'écart.</summary>
public sealed class UnmatchedEntries(IFilmRecoDb db, ICurrentUser currentUser, FilmCache filmCache)
{
    public async Task<IReadOnlyList<UnmatchedEntry>> ListAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        return await db.LibraryEntries
            .Where(e => e.UserId == userId && e.Status == MatchStatus.Unmatched)
            .OrderBy(e => e.Title)
            .Select(e => new UnmatchedEntry(e.Id, e.Title, e.Year, e.Rating, e.Watched, e.InWatchlist, e.LetterboxdUri))
            .ToListAsync(cancellationToken);
    }

    public async Task MatchAsync(Guid entryId, int tmdbId, CancellationToken cancellationToken)
    {
        if (tmdbId <= 0)
        {
            throw new InvalidInputException("Identifiant TMDB invalide.");
        }

        var entry = await FindAsync(entryId, cancellationToken);
        var id = new TmdbId(tmdbId);
        _ = await filmCache.GetOrFetchAsync(id, cancellationToken)
            ?? throw new InvalidInputException($"Le film TMDB {tmdbId} est introuvable.");

        entry.MatchManually(id);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task IgnoreAsync(Guid entryId, CancellationToken cancellationToken)
    {
        var entry = await FindAsync(entryId, cancellationToken);
        entry.Ignore();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<LibraryEntry> FindAsync(Guid entryId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        return await db.LibraryEntries.FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Film introuvable dans votre bibliothèque.");
    }
}
