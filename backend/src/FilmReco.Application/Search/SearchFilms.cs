using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;

namespace FilmReco.Application.Search;

/// <summary>Critères de recherche. Tous facultatifs.</summary>
public sealed record SearchCriteria(int? GenreId, int? Decade, string? Country, int? MinRuntime, int? MaxRuntime, bool OnlyMyPlatforms = false);

/// <summary>Recherche par critères dans TMDB, résultats non vus triés par affinité avec le profil.</summary>
public sealed class SearchFilms(
    IFilmCatalog catalog,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int PagesToExplore = 3;

    public async Task<IReadOnlyList<RankedFilm>> HandleAsync(SearchCriteria criteria, CancellationToken cancellationToken)
    {
        Validate(criteria);

        var query = new DiscoverQuery(
            GenreId: criteria.GenreId,
            FromYear: criteria.Decade,
            ToYear: criteria.Decade + 9,
            OriginCountry: criteria.Country?.ToUpperInvariant(),
            MinRuntime: criteria.MinRuntime,
            MaxRuntime: criteria.MaxRuntime,
            MinVoteCount: 100,
            Sort: DiscoverSort.Popularity);

        var pages = await Task.WhenAll(Enumerable.Range(1, PagesToExplore)
            .Select(page => catalog.DiscoverAsync(query, page, cancellationToken)));

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);

        return await ranker.RankAsync(
            profile, pages.SelectMany(p => p), snapshot, new RankingOptions(
                Limit: 24,
                DetailsBudget: 40,
                ProviderIds: await platforms.FilterAsync(criteria.OnlyMyPlatforms, cancellationToken)), cancellationToken);
    }

    private static void Validate(SearchCriteria c)
    {
        if (c.GenreId is <= 0)
            throw new InvalidInputException("Genre invalide.");
        if (c.Decade is { } d && (d < 1900 || d > 2030 || d % 10 != 0))
            throw new InvalidInputException("Décennie invalide.");
        if (c.Country is { } country && (country.Length != 2 || !country.All(char.IsAsciiLetter)))
            throw new InvalidInputException("Pays invalide (code ISO à deux lettres attendu).");
        if (c.MinRuntime is < 0 or > 600 || c.MaxRuntime is < 0 or > 600 || c.MinRuntime > c.MaxRuntime)
            throw new InvalidInputException("Durée invalide.");
    }
}
