using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Domain.Tests.Taste;

public class TasteProfileTests
{
    private static int _nextId = 1;

    private static WatchedFilm Film(
        decimal? rating,
        string[]? genres = null,
        string[]? directors = null,
        int? year = 2000,
        int? runtime = 110,
        string[]? countries = null) =>
        new(new Film(
            new TmdbId(Interlocked.Increment(ref _nextId)),
            "Film",
            "Film",
            year,
            runtime,
            null,
            genres ?? [],
            directors ?? [],
            countries ?? [],
            DateTimeOffset.UnixEpoch), rating);

    [Fact]
    public void Empty_history_gives_an_empty_neutral_profile()
    {
        var profile = TasteProfile.Build([]);

        Assert.True(profile.IsEmpty);
        Assert.Null(profile.AverageRating);
        Assert.Equal(0, profile.AffinityFor(TasteDimension.Genre, "Drama"));
    }

    [Fact]
    public void Well_rated_genre_has_higher_affinity_than_badly_rated_genre()
    {
        var profile = TasteProfile.Build(
        [
            Film(5, genres: ["Thriller"]), Film(4.5m, genres: ["Thriller"]), Film(5, genres: ["Thriller"]),
            Film(1.5m, genres: ["Horror"]), Film(2, genres: ["Horror"]), Film(1, genres: ["Horror"]),
        ]);

        Assert.True(profile.AffinityFor(TasteDimension.Genre, "Thriller") > 0);
        Assert.True(profile.AffinityFor(TasteDimension.Genre, "Horror") < 0);
    }

    [Fact]
    public void Ratings_are_centered_on_my_own_average()
    {
        // Je note tout entre 4 et 5 : un 4 est pour moi une déception relative.
        var profile = TasteProfile.Build(
        [
            Film(5, genres: ["A"]), Film(5, genres: ["A"]), Film(5, genres: ["A"]),
            Film(4, genres: ["B"]), Film(4, genres: ["B"]), Film(4, genres: ["B"]),
        ]);

        Assert.Equal(4.5, profile.ReferenceRating);
        Assert.True(profile.AffinityFor(TasteDimension.Genre, "A") > 0);
        Assert.True(profile.AffinityFor(TasteDimension.Genre, "B") < 0);
    }

    [Fact]
    public void Few_ratings_are_centered_on_three()
    {
        var profile = TasteProfile.Build([Film(4, genres: ["A"]), Film(4, genres: ["A"])]);

        Assert.Equal(TasteProfile.NeutralRating, profile.ReferenceRating);
        Assert.True(profile.AffinityFor(TasteDimension.Genre, "A") > 0);
    }

    [Fact]
    public void Smoothing_favours_a_director_seen_often_over_a_one_off()
    {
        var films = new List<WatchedFilm> { Film(5, directors: ["Une fois"]) };
        films.AddRange(Enumerable.Range(0, 6).Select(_ => Film(4.5m, directors: ["Souvent"])));
        films.AddRange(Enumerable.Range(0, 6).Select(_ => Film(2.5m, directors: ["Autre"])));

        var profile = TasteProfile.Build(films);

        Assert.True(
            profile.AffinityFor(TasteDimension.Director, "Souvent") > profile.AffinityFor(TasteDimension.Director, "Une fois"));
    }

    [Fact]
    public void Unrated_watched_films_count_as_a_weak_positive_signal()
    {
        var profile = TasteProfile.Build([Film(null, genres: ["Documentary"])]);

        var weight = Assert.Single(profile.WeightsFor(TasteDimension.Genre));
        Assert.Equal(1, weight.FilmCount);
        Assert.Equal(0, weight.RatedCount);
        Assert.Null(weight.AverageRating);
        Assert.Equal(TasteProfile.UnratedSignal / (1 + TasteProfile.Smoothing), weight.Affinity, precision: 6);
    }

    [Fact]
    public void Affinity_stays_between_minus_one_and_one()
    {
        var films = Enumerable.Range(0, 50).Select(_ => Film(5, genres: ["A"]))
            .Concat(Enumerable.Range(0, 50).Select(_ => Film(0.5m, genres: ["B"])));

        var profile = TasteProfile.Build(films);

        Assert.All(profile.WeightsFor(TasteDimension.Genre), w => Assert.InRange(w.Affinity, -1, 1));
    }

    [Fact]
    public void Counts_and_average_rating_per_value()
    {
        var profile = TasteProfile.Build(
        [
            Film(4, genres: ["Drama", "Romance"]),
            Film(2, genres: ["Drama"]),
            Film(null, genres: ["Drama"]),
        ]);

        var drama = profile.WeightsFor(TasteDimension.Genre).Single(w => w.Key == "Drama");
        Assert.Equal(3, drama.FilmCount);
        Assert.Equal(2, drama.RatedCount);
        Assert.Equal(3.0, drama.AverageRating);
        Assert.Equal(3, profile.FilmCount);
        Assert.Equal(2, profile.RatedCount);
    }

    [Fact]
    public void Same_film_twice_is_counted_once()
    {
        var film = Film(4, genres: ["Drama"]);

        var profile = TasteProfile.Build([film, film]);

        Assert.Equal(1, profile.FilmCount);
    }

    [Fact]
    public void Decades_countries_and_runtimes_are_profiled()
    {
        var profile = TasteProfile.Build(
        [
            Film(5, year: 1995, runtime: 170, countries: ["US"]),
            Film(5, year: 1999, runtime: 85, countries: ["US", "FR"]),
        ]);

        Assert.Equal(2, profile.WeightsFor(TasteDimension.Decade).Single(w => w.Key == "1990").FilmCount);
        Assert.Equal(2, profile.WeightsFor(TasteDimension.Country).Single(w => w.Key == "US").FilmCount);
        Assert.Equivalent(
            new[] { RuntimeBuckets.UnderNinety, RuntimeBuckets.OverTwoAndHalfHours },
            profile.WeightsFor(TasteDimension.Runtime).Select(w => w.Key));
    }

    [Theory]
    [InlineData(1959, "1950")]
    [InlineData(2000, "2000")]
    [InlineData(null, null)]
    public void Decade_of_year(int? year, string? expected)
    {
        Assert.Equal(expected, TasteProfile.DecadeOf(year));
    }

    [Theory]
    [InlineData(89, RuntimeBuckets.UnderNinety)]
    [InlineData(90, RuntimeBuckets.NinetyToTwoHours)]
    [InlineData(149, RuntimeBuckets.TwoHoursToTwoAndHalf)]
    [InlineData(150, RuntimeBuckets.OverTwoAndHalfHours)]
    [InlineData(0, null)]
    [InlineData(null, null)]
    public void Runtime_buckets(int? minutes, string? expected)
    {
        Assert.Equal(expected, TasteProfile.RuntimeBucketOf(minutes));
    }

    [Theory]
    [InlineData(5.0, 3.0, 1.0)]
    [InlineData(4.0, 3.0, 0.5)]
    [InlineData(0.5, 4.5, -1.0)]
    public void Signal_is_the_halved_gap_to_reference_and_clamped(double rating, double reference, double expected)
    {
        Assert.Equal(expected, TasteProfile.Signal((decimal)rating, reference), precision: 6);
    }

    [Fact]
    public void Hints_steer_affinities_without_counting_as_watched_films()
    {
        var watched = new[] { Film(4, genres: ["Horreur"]), Film(4, genres: ["Comédie"]) };
        var notInterested = Film(null, genres: ["Horreur"]).Film;
        var toWatch = Film(null, genres: ["Comédie"]).Film;

        var plain = TasteProfile.Build(watched);
        var steered = TasteProfile.Build(watched,
        [
            new TasteHint(notInterested, TasteProfile.NotInterestedSignal),
            new TasteHint(toWatch, TasteProfile.ToWatchSignal),
        ]);

        Assert.True(steered.AffinityFor(TasteDimension.Genre, "Horreur") < plain.AffinityFor(TasteDimension.Genre, "Horreur"));
        Assert.True(steered.AffinityFor(TasteDimension.Genre, "Comédie") >= plain.AffinityFor(TasteDimension.Genre, "Comédie"));
        Assert.Equal(2, steered.FilmCount);
        Assert.Equal(1, steered.WeightsFor(TasteDimension.Genre).Single(w => w.Key == "Horreur").FilmCount);
    }

    [Fact]
    public void Hint_on_a_watched_film_is_ignored()
    {
        var watched = Film(4, genres: ["Drame"]);

        var profile = TasteProfile.Build([watched], [new TasteHint(watched.Film, TasteProfile.NotInterestedSignal)]);

        Assert.Equal(TasteProfile.Build([watched]).AffinityFor(TasteDimension.Genre, "Drame"), profile.AffinityFor(TasteDimension.Genre, "Drame"));
    }
}
