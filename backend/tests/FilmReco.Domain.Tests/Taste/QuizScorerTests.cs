using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Domain.Tests.Taste;

public class QuizScorerTests
{
    private static readonly TasteProfile Profile = TasteProfile.Build(
    [
        new WatchedFilm(new Film(new TmdbId(1), "a", "a", 1995, 120, null, ["Thriller"], ["Michael Mann"], ["US"], DateTimeOffset.UnixEpoch), 5),
        new WatchedFilm(new Film(new TmdbId(2), "b", "b", 1995, 120, null, ["Comédie"], ["Someone"], ["US"], DateTimeOffset.UnixEpoch), 3),
    ]);

    private static FilmFeatures F(string genre, string director = "X", int year = 2000, int? runtime = 100) =>
        new([genre], [director], ["US"], year, runtime);

    [Fact]
    public void Without_adjustment_score_equals_affinity()
    {
        var film = F("Thriller");

        Assert.Equal(AffinityScorer.Score(Profile, film).Score, QuizScorer.Score(Profile, film, QuizAdjustment.None).Score);
    }

    [Fact]
    public void Mood_bonus_lifts_matching_genres_and_lowers_unwanted_ones()
    {
        var adjustment = new QuizAdjustment { GenreBonus = new Dictionary<string, double> { ["Comédie"] = 1, ["Horreur"] = -1 } };

        var comedy = QuizScorer.Score(Profile, F("Comédie"), adjustment);
        var horror = QuizScorer.Score(Profile, F("Horreur"), adjustment);

        Assert.True(comedy.Score.Value > AffinityScorer.Score(Profile, F("Comédie")).Score.Value + 20);
        Assert.True(horror.Score < AffinityScorer.Score(Profile, F("Horreur")).Score);
        Assert.Equal("Comédie", comedy.Reasons[0].Key);
    }

    [Fact]
    public void Novelty_favours_unknown_directors()
    {
        var discovery = new QuizAdjustment { PreferNovelty = true };

        var known = QuizScorer.Score(Profile, F("Drame", "Michael Mann"), discovery).Score.Value - AffinityScorer.Score(Profile, F("Drame", "Michael Mann")).Score.Value;
        var baseline = AffinityScorer.Score(Profile, F("Drame", "Inconnu")).Score.Value;
        var unknown = QuizScorer.Score(Profile, F("Drame", "Inconnu"), discovery).Score.Value - baseline;

        Assert.Equal(0, known, precision: 6);
        Assert.Equal((100 - baseline) * QuizAdjustment.NoveltyWeight, unknown, precision: 6);
    }

    [Fact]
    public void Filters_reject_excluded_genres_long_films_and_wrong_era()
    {
        var adjustment = new QuizAdjustment
        {
            ExcludedGenres = new HashSet<string> { "Horreur" },
            MaxRuntime = 110,
            FromYear = 1980,
            ToYear = 2009,
        };

        Assert.True(adjustment.Accepts(F("Drame", year: 1995, runtime: 100)));
        Assert.True(adjustment.Accepts(F("Drame", year: 1995, runtime: null)));
        Assert.False(adjustment.Accepts(F("Horreur", year: 1995)));
        Assert.False(adjustment.Accepts(F("Drame", year: 1995, runtime: 150)));
        Assert.False(adjustment.Accepts(F("Drame", year: 1970)));
        Assert.False(adjustment.Accepts(F("Drame", year: 2015)));
    }

    [Fact]
    public void Merge_adds_bonuses_and_keeps_strictest_filters()
    {
        var a = new QuizAdjustment { GenreBonus = new Dictionary<string, double> { ["Comédie"] = 0.8 }, MaxRuntime = 130 };
        var b = new QuizAdjustment
        {
            GenreBonus = new Dictionary<string, double> { ["Comédie"] = 0.5, ["Romance"] = 0.5 },
            MaxRuntime = 100,
            ExcludedGenres = new HashSet<string> { "Horreur" },
        };

        var merged = a.Merge(b);

        Assert.Equal(1, merged.GenreBonus["Comédie"]);
        Assert.Equal(0.5, merged.GenreBonus["Romance"]);
        Assert.Equal(100, merged.MaxRuntime);
        Assert.Contains("Horreur", merged.ExcludedGenres);
    }

    [Fact]
    public void Bonus_never_saturates_so_affinity_order_is_kept()
    {
        var adjustment = new QuizAdjustment { GenreBonus = new Dictionary<string, double> { ["Thriller"] = 1, ["Comédie"] = 1 }, PreferNovelty = true };

        var loved = QuizScorer.Score(Profile, F("Thriller", "Nouveau"), adjustment).Score.Value;
        var liked = QuizScorer.Score(Profile, F("Comédie", "Nouveau"), adjustment).Score.Value;

        Assert.True(loved < 100);
        Assert.True(loved > liked);
    }

    [Fact]
    public void Score_stays_within_bounds()
    {
        var adjustment = new QuizAdjustment { GenreBonus = new Dictionary<string, double> { ["Thriller"] = 1 }, PreferNovelty = true };

        Assert.InRange(QuizScorer.Score(Profile, F("Thriller", "Nouveau"), adjustment).Score.Value, 0, 100);
    }
}
