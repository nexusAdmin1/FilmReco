using FilmReco.Application.Abstractions;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Watchlist;

/// <summary>Ma watchlist (Letterboxd + « À voir »), films non vus, triés par affinité.</summary>
public sealed class GetWatchlist(
    IFilmRecoDb db,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int MaxFilms = 500;

    public async Task<IReadOnlyList<RankedFilm>> HandleAsync(bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var ids = snapshot.Watchlist.Where(id => !snapshot.Hidden.Contains(id)).Take(MaxFilms).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var films = await db.Films.AsNoTracking().Where(f => ids.Contains(f.Id)).ToListAsync(cancellationToken);
        var candidates = films.Select(f => new CatalogFilm(f.Id, f.Title, f.OriginalTitle, f.Year, f.PosterPath, f.Genres, 0, 0, 0));

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        return await ranker.RankAsync(
            profile,
            candidates,
            snapshot,
            new RankingOptions(
                Limit: MaxFilms,
                DetailsBudget: MaxFilms,
                ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);
    }
}
