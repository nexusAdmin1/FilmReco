using FilmReco.Application.Abstractions;
using FilmReco.Application.Profile;

namespace FilmReco.Application.Stats;

/// <param name="TotalMinutes">Somme des durées connues.</param>
/// <param name="UndatedCount">Films vus sans date (l'export Letterboxd ne la donne pas toujours).</param>
/// <param name="CountryCount">Nombre de pays de production différents.</param>
public sealed record StatsView(
    int FilmCount,
    int TotalMinutes,
    int RatedCount,
    double? AverageRating,
    int CountryCount,
    int DirectorCount,
    IReadOnlyList<YearStat> Years,
    int UndatedCount,
    IReadOnlyList<DirectorStat> TopDirectors,
    StatFilm? Longest,
    StatFilm? Shortest,
    StatFilm? Oldest,
    StatFilm? Newest);

/// <param name="Year">Année de visionnage.</param>
public sealed record YearStat(int Year, int Count, int Minutes, double? AverageRating);

public sealed record DirectorStat(string Name, int Count, double? AverageRating);

public sealed record StatFilm(int TmdbId, string Title, int? Year, string? PosterPath, int? RuntimeMinutes);

/// <summary>Statistiques de visionnage façon « bilan Letterboxd ».</summary>
public sealed class GetStats(TasteProfileLoader loader, ICurrentUser currentUser)
{
    private const int MaxDirectors = 10;

    public async Task<StatsView> HandleAsync(CancellationToken cancellationToken)
    {
        var (_, films) = await loader.LoadAsync(currentUser.Id, cancellationToken);

        var rated = films.Where(f => f.Rating is not null).ToList();

        var years = films
            .Where(f => f.LastWatchedOn is not null)
            .GroupBy(f => f.LastWatchedOn!.Value.Year)
            .OrderBy(g => g.Key)
            .Select(g => new YearStat(g.Key, g.Count(), g.Sum(f => f.Film.RuntimeMinutes ?? 0), Average(g)))
            .ToList();

        var directors = films
            .SelectMany(f => f.Film.Directors.Select(d => (Director: d, Entry: f)))
            .GroupBy(x => x.Director, StringComparer.Ordinal)
            .Where(g => g.Count() >= 2)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => Average(g.Select(x => x.Entry)) ?? 0)
            .ThenBy(g => g.Key, StringComparer.CurrentCulture)
            .Take(MaxDirectors)
            .Select(g => new DirectorStat(g.Key, g.Count(), Average(g.Select(x => x.Entry))))
            .ToList();

        var withRuntime = films.Where(f => f.Film.RuntimeMinutes is > 0).ToList();
        var withYear = films.Where(f => f.Film.Year is not null).ToList();

        return new StatsView(
            films.Count,
            withRuntime.Sum(f => f.Film.RuntimeMinutes!.Value),
            rated.Count,
            Average(films),
            films.SelectMany(f => f.Film.Countries).Distinct(StringComparer.Ordinal).Count(),
            films.SelectMany(f => f.Film.Directors).Distinct(StringComparer.Ordinal).Count(),
            years,
            films.Count(f => f.LastWatchedOn is null),
            directors,
            ToStat(withRuntime.MaxBy(f => f.Film.RuntimeMinutes)),
            ToStat(withRuntime.MinBy(f => f.Film.RuntimeMinutes)),
            ToStat(withYear.MinBy(f => f.Film.Year)),
            ToStat(withYear.MaxBy(f => f.Film.Year)));
    }

    private static double? Average(IEnumerable<WatchedFilmEntry> films)
    {
        var ratings = films.Where(f => f.Rating is not null).Select(f => (double)f.Rating!.Value).ToList();
        return ratings.Count == 0 ? null : Math.Round(ratings.Average(), 2);
    }

    private static StatFilm? ToStat(WatchedFilmEntry? entry) => entry is null
        ? null
        : new StatFilm(entry.Film.Id.Value, entry.Film.Title, entry.Film.Year, entry.Film.PosterPath, entry.Film.RuntimeMinutes);
}
