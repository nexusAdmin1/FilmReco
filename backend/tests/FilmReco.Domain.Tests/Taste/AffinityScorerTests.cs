using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Domain.Tests.Taste;

public class AffinityScorerTests
{
    private static int _nextId = 10_000;

    private static WatchedFilm Seen(decimal rating, string genre, string director, int year = 1995, string country = "US", int runtime = 120) =>
        new(new Film(new TmdbId(Interlocked.Increment(ref _nextId)), "x", "x", year, runtime, null, [genre], [director], [country], DateTimeOffset.UnixEpoch), rating);

    /// <summary>J'adore les thrillers de Mann des années 90, je n'aime pas l'horreur récente.</summary>
    private static readonly TasteProfile Profile = TasteProfile.Build(
    [
        Seen(5, "Thriller", "Michael Mann"), Seen(5, "Thriller", "Michael Mann"), Seen(4.5m, "Thriller", "Michael Mann"),
        Seen(4.5m, "Crime", "David Fincher"), Seen(4, "Crime", "David Fincher"),
        Seen(1.5m, "Horreur", "Inconnu", year: 2015, country: "GB", runtime: 85),
        Seen(2, "Horreur", "Inconnu", year: 2016, country: "GB", runtime: 85),
        Seen(1, "Horreur", "Autre", year: 2018, country: "GB", runtime: 85),
    ]);

    private static FilmFeatures Features(
        string[]? genres = null, string[]? directors = null, string[]? countries = null,
        int? year = null, int? runtime = null, double? vote = null, int votes = 0) =>
        new(genres ?? [], directors ?? [], countries ?? [], year, runtime, vote, votes);

    [Fact]
    public void Film_matching_the_profile_scores_high_and_opposite_film_scores_low()
    {
        var liked = AffinityScorer.Score(Profile, Features(["Thriller"], ["Michael Mann"], ["US"], 1996, 130));
        var disliked = AffinityScorer.Score(Profile, Features(["Horreur"], ["Autre"], ["GB"], 2017, 85));

        Assert.True(liked.Score.Value > 75, $"score {liked.Score.Value}");
        Assert.True(disliked.Score.Value < 25, $"score {disliked.Score.Value}");
    }

    [Fact]
    public void Unknown_film_is_neutral()
    {
        var result = AffinityScorer.Score(Profile, Features(["Western"], ["Sergio Leone"], ["IT"]));

        Assert.Equal(50, result.Score.Value, precision: 6);
        Assert.Empty(result.Reasons);
    }

    [Fact]
    public void Empty_profile_gives_neutral_scores()
    {
        var result = AffinityScorer.Score(TasteProfile.Build([]), Features(["Thriller"], year: 1995));

        Assert.Equal(50, result.Score.Value, precision: 6);
    }

    [Fact]
    public void Partial_features_are_scored_on_what_is_known()
    {
        var genreOnly = AffinityScorer.Score(Profile, Features(["Thriller"]));

        Assert.True(genreOnly.Score.Value > 50);
    }

    [Fact]
    public void Best_director_counts_not_the_average()
    {
        var withMann = AffinityScorer.Score(Profile, Features(directors: ["Michael Mann", "Inconnu"]));
        var withoutMann = AffinityScorer.Score(Profile, Features(directors: ["Inconnu"]));

        Assert.True(withMann.Score > withoutMann.Score);
        Assert.Equal("Michael Mann", withMann.Reasons[0].Key);
    }

    [Fact]
    public void Public_rating_breaks_ties()
    {
        var acclaimed = AffinityScorer.Score(Profile, Features(["Crime"], vote: 8.4, votes: 5000));
        var panned = AffinityScorer.Score(Profile, Features(["Crime"], vote: 4.5, votes: 5000));
        var unknownVotes = AffinityScorer.Score(Profile, Features(["Crime"], vote: 9.5, votes: 3));

        Assert.True(acclaimed.Score > panned.Score);
        Assert.Equal(AffinityScorer.Score(Profile, Features(["Crime"])).Score, unknownVotes.Score);
    }

    [Fact]
    public void Reasons_are_positive_and_at_most_three()
    {
        var result = AffinityScorer.Score(Profile, Features(["Thriller", "Crime", "Horreur"], ["Michael Mann"], ["US"], 1995, 130));

        Assert.InRange(result.Reasons.Count, 1, 3);
        Assert.All(result.Reasons, r => Assert.True(r.Affinity > 0));
        Assert.DoesNotContain(result.Reasons, r => r.Key == "Horreur");
    }

    [Fact]
    public void Score_is_always_between_0_and_100()
    {
        var extreme = AffinityScorer.Score(Profile, Features(["Thriller"], ["Michael Mann"], ["US"], 1995, 130, vote: 10, votes: 100_000));

        Assert.InRange(extreme.Score.Value, 0, 100);
    }

    [Fact]
    public void Breakdown_points_add_up_to_the_score()
    {
        var film = Features(["Thriller", "Horreur"], ["Michael Mann"], ["US"], 1996, 130, vote: 7.8, votes: 900);

        var breakdown = AffinityScorer.Explain(Profile, film);
        var total = 50 + breakdown.Items.Sum(i => i.Points) + (breakdown.QualityPoints ?? 0);

        Assert.Equal(AffinityScorer.Score(Profile, film).Score, breakdown.Score);
        Assert.Equal(breakdown.Score.Value, total, precision: 6);
        Assert.True(breakdown.Items.Single(i => i.Dimension == TasteDimension.Director).Points > 0);
        Assert.Equal(2, breakdown.Items.Single(i => i.Dimension == TasteDimension.Genre).Keys.Count);
        Assert.NotNull(breakdown.QualityPoints);
    }
}
