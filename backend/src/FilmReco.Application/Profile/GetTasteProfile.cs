using FilmReco.Application.Abstractions;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Profile;

public sealed record ProfileView(
    ProfileSummary Summary,
    IReadOnlyList<TasteWeightView> Genres,
    IReadOnlyList<TasteWeightView> Directors,
    IReadOnlyList<TasteWeightView> Decades,
    IReadOnlyList<TasteWeightView> Countries,
    IReadOnlyList<TasteWeightView> Runtimes,
    IReadOnlyList<FavoriteFilm> Favorites);

public sealed record ProfileSummary(int FilmCount, int RatedCount, double? AverageRating, IReadOnlyList<RatingBucket> RatingHistogram);

public sealed record RatingBucket(double Rating, int Count);

/// <summary>Poids d'une valeur du profil ; Affinity va de -1 (rejet) à +1 (coup de cœur).</summary>
public sealed record TasteWeightView(string Key, int FilmCount, int RatedCount, double? AverageRating, double Affinity);

public sealed record FavoriteFilm(int TmdbId, string Title, int? Year, string? PosterPath, double Rating);

/// <summary>Écran d'accueil : le profil de goût, axe par axe.</summary>
public sealed class GetTasteProfile(TasteProfileLoader loader, ICurrentUser currentUser)
{
    private const int MaxDirectors = 12;
    private const int MaxCountries = 12;
    private const int MaxFavorites = 12;

    public async Task<ProfileView> HandleAsync(CancellationToken cancellationToken)
    {
        var (profile, films) = await loader.LoadAsync(currentUser.Id, cancellationToken);

        var histogram = Enumerable.Range(1, 10)
            .Select(i => i / 2.0)
            .Select(r => new RatingBucket(r, films.Count(f => f.Rating is { } x && (double)x == r)))
            .ToList();

        var favorites = films
            .Where(f => f.Rating is not null)
            .OrderByDescending(f => f.Rating)
            .ThenByDescending(f => f.LastWatchedOn)
            .ThenBy(f => f.Film.Title, StringComparer.Ordinal)
            .Take(MaxFavorites)
            .Select(f => new FavoriteFilm(f.Film.Id.Value, f.Film.Title, f.Film.Year, f.Film.PosterPath, (double)f.Rating!.Value))
            .ToList();

        return new ProfileView(
            new ProfileSummary(profile.FilmCount, profile.RatedCount, profile.AverageRating, histogram),
            Genres: ByAffinity(profile, TasteDimension.Genre, minFilms: 1, take: int.MaxValue),
            Directors: ByAffinity(profile, TasteDimension.Director, minFilms: 2, take: MaxDirectors),
            Decades: [.. Weights(profile, TasteDimension.Decade).OrderBy(w => w.Key, StringComparer.Ordinal)],
            Countries: ByAffinity(profile, TasteDimension.Country, minFilms: 2, take: MaxCountries),
            Runtimes: [.. Weights(profile, TasteDimension.Runtime).OrderBy(w => RuntimeOrder(w.Key))],
            Favorites: favorites);
    }

    private static List<TasteWeightView> ByAffinity(TasteProfile profile, TasteDimension dimension, int minFilms, int take) =>
        [.. Weights(profile, dimension)
            .Where(w => w.FilmCount >= minFilms)
            .OrderByDescending(w => w.Affinity)
            .ThenByDescending(w => w.FilmCount)
            .Take(take)];

    private static IEnumerable<TasteWeightView> Weights(TasteProfile profile, TasteDimension dimension) =>
        profile.WeightsFor(dimension).Select(w =>
            new TasteWeightView(w.Key, w.FilmCount, w.RatedCount, Round(w.AverageRating), Math.Round(w.Affinity, 3)));

    private static int RuntimeOrder(string key)
    {
        var index = RuntimeBuckets.All.ToList().IndexOf(key);
        return index < 0 ? int.MaxValue : index;
    }

    private static double? Round(double? value) => value is { } v ? Math.Round(v, 2) : null;
}
