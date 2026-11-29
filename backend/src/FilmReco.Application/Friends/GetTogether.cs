using FilmReco.Application.Abstractions;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Application.Suggestions;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Friends;

/// <param name="Score">Score commun : la moyenne des deux, pénalisée quand l'un aime beaucoup moins que l'autre.</param>
public sealed record TogetherFilm(RankedFilm Film, double MyScore, double FriendScore, double Score);

/// <param name="Pending">Films de l'ami encore en cours de rapprochement : les résultats s'affinent ensuite.</param>
public sealed record TogetherView(string FriendName, int FriendFilmCount, int Pending, bool ProfileIsEmpty, IReadOnlyList<TogetherFilm> Films);

/// <summary>
/// « Soirée à deux » : des films que ni moi ni mon ami n'avons vus, qui plaisent aux deux profils.
/// Les candidats viennent des goûts des deux ; chacun est noté avec les deux profils, puis on garde
/// les films qui font consensus (un film adoré par l'un et détesté par l'autre descend).
/// </summary>
public sealed class GetTogether(
    FriendList friends,
    TasteCandidates candidates,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int Limit = 24;

    public async Task<TogetherView> HandleAsync(Guid friendId, bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var friend = await friends.FindAsync(friendId, cancellationToken);
        var status = (await friends.ListAsync(cancellationToken)).Single(f => f.Id == friendId);

        var (me, myWatched) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var (them, theirWatched) = await profileLoader.LoadAsync(friend.LibraryUserId, cancellationToken);
        if (me.IsEmpty || them.IsEmpty)
        {
            return new TogetherView(friend.Name, status.FilmCount, status.Pending, true, []);
        }

        var myPool = await candidates.ForAsync(me, myWatched, seedCount: 5, genreCount: 2, cancellationToken);
        var theirPool = await candidates.ForAsync(them, theirWatched, seedCount: 5, genreCount: 2, cancellationToken);

        // Rien de ce que l'un ou l'autre a déjà vu.
        var mine = await library.LoadAsync(currentUser.Id, cancellationToken);
        var theirs = await library.LoadAsync(friend.LibraryUserId, cancellationToken);
        var combined = mine with { Watched = mine.Watched.Union(theirs.Watched).ToHashSet() };

        var similarTo = myPool.SimilarTo.Concat(theirPool.SimilarTo)
            .GroupBy(kv => kv.Key)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.SelectMany(kv => kv.Value).Distinct().Take(2)]);

        var ranked = await ranker.RankAsync(
            me,
            myPool.Films.Concat(theirPool.Films),
            combined,
            new RankingOptions(
                Limit: 80,
                DetailsBudget: 80,
                SimilarTo: similarTo,
                ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);

        var films = ranked
            .Select(f =>
            {
                var features = new FilmFeatures(f.Genres, f.Directors, f.Countries, f.Year, f.RuntimeMinutes);
                var myScore = AffinityScorer.Score(me, features).Score.Value;
                var theirScore = AffinityScorer.Score(them, features).Score.Value;
                var together = ((myScore + theirScore) / 2) - (Math.Abs(myScore - theirScore) / 4);
                return new TogetherFilm(f, Math.Round(myScore, 1), Math.Round(theirScore, 1), Math.Round(together, 1));
            })
            .OrderByDescending(f => f.Score)
            .Take(Limit)
            .ToList();

        return new TogetherView(friend.Name, status.FilmCount, status.Pending, false, films);
    }
}
