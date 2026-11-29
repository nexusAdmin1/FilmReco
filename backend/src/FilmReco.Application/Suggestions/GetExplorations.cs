using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Suggestions;

/// <param name="Genres">Genres explorés (peu ou pas vus).</param>
/// <param name="Countries">Pays explorés (codes ISO).</param>
public sealed record HiddenGemsView(bool ProfileIsEmpty, IReadOnlyList<string> Genres, IReadOnlyList<string> Countries, IReadOnlyList<RankedFilm> Films);

/// <summary>
/// Deux autres façons de proposer des films :
/// - « Pépites hors de vos habitudes » : très bien notés, dans des genres et des pays que je regarde peu,
///   classés par affinité sur les autres critères (réalisateur, époque, durée) ;
/// - « Nouveautés » : sorties de ces derniers mois, classées par affinité.
/// </summary>
public sealed class GetExplorations(
    IFilmCatalog catalog,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    private const int GenresToExplore = 3;
    private const int CountriesToExplore = 3;
    private const int NewReleasePages = 3;
    private static readonly TimeSpan NewReleaseWindow = TimeSpan.FromDays(150);

    /// <summary>Téléfilm : rarement une pépite.</summary>
    private const int TvMovieGenreId = 10770;

    /// <summary>Cinématographies riches, candidates à l'exploration.</summary>
    private static readonly string[] CinemaCountries =
        ["FR", "JP", "KR", "IT", "DE", "ES", "IN", "MX", "BR", "IR", "DK", "SE", "HK", "TW", "AR", "PL", "RO", "TR", "BE", "GB", "US", "CN", "NO", "FI"];

    /// <summary>Taille du vivier « peu vus » dans lequel on pioche chaque semaine.</summary>
    private const int ExplorationPool = 6;

    /// <summary>En dessous, le genre ou le pays est plutôt rejeté : inutile d'insister.</summary>
    private const double DislikedAffinity = -0.1;

    public async Task<HiddenGemsView> HiddenGemsAsync(bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        if (profile.IsEmpty)
        {
            return new HiddenGemsView(true, [], [], []);
        }

        // La sélection change chaque semaine, pour ne pas toujours explorer les mêmes horizons.
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var random = new Random(today.Year * 100 + System.Globalization.ISOWeek.GetWeekOfYear(today.ToDateTime(TimeOnly.MinValue)));

        var genreWeights = profile.WeightsFor(TasteDimension.Genre).ToDictionary(w => w.Key, StringComparer.OrdinalIgnoreCase);
        var genres = LeastWatched(
                (await Tmdb.OrEmptyAsync(() => catalog.GetGenresAsync(cancellationToken))).Where(g => g.Id != TvMovieGenreId),
                g => genreWeights.GetValueOrDefault(g.Name),
                random)
            .Take(GenresToExplore)
            .ToList();

        var countryWeights = profile.WeightsFor(TasteDimension.Country).ToDictionary(w => w.Key, StringComparer.OrdinalIgnoreCase);
        var countries = LeastWatched(CinemaCountries, c => countryWeights.GetValueOrDefault(c), random)
            .Take(CountriesToExplore)
            .ToList();

        var queries = genres.Select(g => new DiscoverQuery(GenreId: g.Id, MinVoteCount: 300, Sort: DiscoverSort.Rating))
            .Concat(countries.Select(c => new DiscoverQuery(OriginCountry: c, MinVoteCount: 300, Sort: DiscoverSort.Rating)));
        var pages = await Task.WhenAll(queries.Select(q => Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(q, 1, cancellationToken))));

        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var films = await ranker.RankAsync(
            profile,
            pages.SelectMany(p => p),
            snapshot,
            new RankingOptions(Limit: 24, DetailsBudget: 50, ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);

        return new HiddenGemsView(false, [.. genres.Select(g => g.Name)], countries, films);
    }

    public async Task<IReadOnlyList<RankedFilm>> NewReleasesAsync(bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var query = new DiscoverQuery(
            MinVoteCount: 30,
            Sort: DiscoverSort.Popularity,
            ReleasedFrom: today.AddDays(-(int)NewReleaseWindow.TotalDays),
            ReleasedTo: today);

        var pages = await Task.WhenAll(Enumerable.Range(1, NewReleasePages)
            .Select(page => Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(query, page, cancellationToken))));

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        return await ranker.RankAsync(
            profile,
            pages.SelectMany(p => p),
            snapshot,
            new RankingOptions(Limit: 24, DetailsBudget: 45, ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);
    }

    /// <summary>
    /// Les valeurs les moins vues (jamais vues d'abord), hors celles qui déplaisent, mélangées au hasard de la semaine.
    /// Pour un gros profil, « peu vu » est relatif : on prend toujours le bas du classement, même si tout a été vu un peu.
    /// </summary>
    private static IEnumerable<T> LeastWatched<T>(IEnumerable<T> values, Func<T, TasteWeight?> weightOf, Random random) =>
        values
            .Select(v => (Value: v, Weight: weightOf(v)))
            .Where(x => x.Weight is null || x.Weight.Affinity > DislikedAffinity)
            .OrderBy(x => x.Weight?.FilmCount ?? 0)
            .Take(ExplorationPool)
            .OrderBy(_ => random.Next())
            .Select(x => x.Value);
}
