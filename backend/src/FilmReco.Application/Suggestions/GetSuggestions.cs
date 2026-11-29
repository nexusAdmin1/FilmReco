using FilmReco.Application.Abstractions;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;

namespace FilmReco.Application.Suggestions;

public sealed record SuggestionsView(bool ProfileIsEmpty, IReadOnlyList<RankedFilm> Films);

/// <summary>Suggestions : films non vus (et pas déjà dans la watchlist), classés par affinité.</summary>
public sealed class GetSuggestions(
    TasteCandidates candidates,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int SeedCount = 8;
    private const int FavoriteGenreCount = 2;

    public async Task<SuggestionsView> HandleAsync(bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var (profile, watched) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        if (profile.IsEmpty)
        {
            return new SuggestionsView(true, []);
        }

        var pool = await candidates.ForAsync(profile, watched, SeedCount, FavoriteGenreCount, cancellationToken);
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);

        var ranked = await ranker.RankAsync(
            profile,
            pool.Films,
            snapshot,
            new RankingOptions(
                Limit: 24,
                DetailsBudget: 50,
                SimilarTo: pool.SimilarTo,
                ExcludeWatchlist: true,
                ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);

        return new SuggestionsView(false, ranked);
    }
}
