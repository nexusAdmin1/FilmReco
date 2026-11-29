using FilmReco.Application.Abstractions;
using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using FilmReco.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Profile;

/// <summary>Charge les films vus et reconnus d'un utilisateur et construit son profil de goût.</summary>
public sealed class TasteProfileLoader(IFilmRecoDb db)
{
    public async Task<(TasteProfile Profile, IReadOnlyList<WatchedFilmEntry> Films)> LoadAsync(UserId userId, CancellationToken cancellationToken)
    {
        var entries = await db.LibraryEntries
            .Where(e => e.UserId == userId
                && e.Watched
                && (e.Status == MatchStatus.Matched || e.Status == MatchStatus.ManuallyMatched))
            .Select(e => new { e.TmdbId, e.Rating, e.LastWatchedOn })
            .ToListAsync(cancellationToken);

        // Les films marqués « Déjà vu » dans FilmReco comptent aussi (sauf s'ils sont déjà dans Letterboxd).
        var known = entries.Where(e => e.TmdbId is not null).Select(e => e.TmdbId!.Value).ToHashSet();
        var seen = await db.FilmMarks
            .Where(m => m.UserId == userId && m.Kind == MarkKind.Seen)
            .Select(m => new { m.TmdbId, m.Rating, m.MarkedAt })
            .ToListAsync(cancellationToken);
        var extra = seen.Where(m => !known.Contains(m.TmdbId)).ToList();

        var ids = known.Concat(extra.Select(m => m.TmdbId)).ToList();
        var films = await db.Films.Where(f => ids.Contains(f.Id)).ToDictionaryAsync(f => f.Id, cancellationToken);

        var watched = entries
            .Where(e => e.TmdbId is { } id && films.ContainsKey(id))
            .Select(e => new WatchedFilmEntry(films[e.TmdbId!.Value], e.Rating, e.LastWatchedOn))
            .Concat(extra
                .Where(m => films.ContainsKey(m.TmdbId))
                .Select(m => new WatchedFilmEntry(films[m.TmdbId], m.Rating, DateOnly.FromDateTime(m.MarkedAt.UtcDateTime))))
            .ToList();

        // « À voir » et « Pas pour moi » orientent aussi le profil : il apprend de l'usage de l'app.
        var watchedIds = watched.Select(w => w.Film.Id).ToHashSet();
        var hintMarks = await db.FilmMarks
            .Where(m => m.UserId == userId && (m.Kind == MarkKind.ToWatch || m.Kind == MarkKind.NotInterested))
            .Select(m => new { m.TmdbId, m.Kind })
            .ToListAsync(cancellationToken);
        var hintIds = hintMarks.Select(m => m.TmdbId).Where(id => !watchedIds.Contains(id)).ToList();
        var hintFilms = await db.Films.Where(f => hintIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, cancellationToken);
        var hints = hintMarks
            .Where(m => hintFilms.ContainsKey(m.TmdbId))
            .Select(m => new TasteHint(
                hintFilms[m.TmdbId],
                m.Kind == MarkKind.NotInterested ? TasteProfile.NotInterestedSignal : TasteProfile.ToWatchSignal));

        return (TasteProfile.Build(watched.Select(w => new WatchedFilm(w.Film, w.Rating)), hints), watched);
    }
}

public sealed record WatchedFilmEntry(Film Film, decimal? Rating, DateOnly? LastWatchedOn);
