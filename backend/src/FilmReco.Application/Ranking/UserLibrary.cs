using FilmReco.Application.Abstractions;
using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Ranking;

/// <summary>
/// Ce que l'utilisateur sait déjà d'un film, toutes sources confondues (Letterboxd + marques FilmReco).
/// </summary>
/// <param name="Watched">Vus (Letterboxd ou « Déjà vu ») : jamais proposés.</param>
/// <param name="Watchlist">À voir (watchlist Letterboxd ou « À voir »), hors films déjà vus.</param>
/// <param name="Hidden">« Pas pour moi » : jamais proposés.</param>
/// <param name="Marks">Marques FilmReco, pour l'affichage.</param>
public sealed record UserLibrarySnapshot(
    IReadOnlySet<TmdbId> Watched,
    IReadOnlySet<TmdbId> Watchlist,
    IReadOnlySet<TmdbId> Hidden,
    IReadOnlyDictionary<TmdbId, MarkKind> Marks)
{
    public static readonly UserLibrarySnapshot Empty = new(
        new HashSet<TmdbId>(), new HashSet<TmdbId>(), new HashSet<TmdbId>(), new Dictionary<TmdbId, MarkKind>());
}

public sealed class UserLibrary(IFilmRecoDb db)
{
    public async Task<UserLibrarySnapshot> LoadAsync(UserId userId, CancellationToken cancellationToken)
    {
        var entries = await db.LibraryEntries
            .Where(e => e.UserId == userId
                && e.TmdbId != null
                && (e.Status == MatchStatus.Matched || e.Status == MatchStatus.ManuallyMatched))
            .Select(e => new { e.TmdbId, e.Watched, e.InWatchlist })
            .ToListAsync(cancellationToken);

        var marks = await db.FilmMarks
            .Where(m => m.UserId == userId)
            .ToDictionaryAsync(m => m.TmdbId, m => m.Kind, cancellationToken);

        var watched = entries.Where(e => e.Watched).Select(e => e.TmdbId!.Value)
            .Concat(marks.Where(m => m.Value == MarkKind.Seen).Select(m => m.Key))
            .ToHashSet();

        var watchlist = entries.Where(e => e.InWatchlist).Select(e => e.TmdbId!.Value)
            .Concat(marks.Where(m => m.Value == MarkKind.ToWatch).Select(m => m.Key))
            .Where(id => !watched.Contains(id))
            .ToHashSet();

        var hidden = marks.Where(m => m.Value == MarkKind.NotInterested).Select(m => m.Key).ToHashSet();

        return new UserLibrarySnapshot(watched, watchlist, hidden, marks);
    }
}
