using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FilmReco.Application.Abstractions;
using FilmReco.Domain.Films;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FilmReco.Infrastructure.Tmdb;

/// <summary>
/// Implémentation de <see cref="IFilmCatalog"/> sur l'API TMDB v3.
/// Les listes (genres, exploration, recommandations) sont gardées quelques heures en mémoire ;
/// les fiches complètes sont, elles, mises en cache en base par l'Application.
/// </summary>
internal sealed class TmdbFilmCatalog(HttpClient http, IOptions<TmdbOptions> options, TimeProvider clock, IMemoryCache cache) : IFilmCatalog
{
    private static readonly TimeSpan ListCacheDuration = TimeSpan.FromHours(6);
    private static readonly TimeSpan GenreCacheDuration = TimeSpan.FromHours(24);
    private static readonly TimeSpan ExtrasCacheDuration = TimeSpan.FromHours(12);
    private const int CastSize = 10;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async Task<IReadOnlyList<FilmCandidate>> SearchAsync(string query, int? year, CancellationToken cancellationToken)
    {
        var url = $"search/movie?query={Uri.EscapeDataString(query)}&include_adult=false&language={options.Value.SearchLanguage}";
        if (year is not null)
        {
            url += $"&primary_release_year={year.Value.ToString(CultureInfo.InvariantCulture)}";
        }

        var page = await http.GetFromJsonAsync<SearchPage>(url, Json, cancellationToken);
        return page?.Results
            .Where(r => r.Id > 0 && !string.IsNullOrWhiteSpace(r.Title))
            .Select(r => new FilmCandidate(new TmdbId(r.Id), r.Title!, r.OriginalTitle ?? r.Title!, ParseYear(r.ReleaseDate), r.Popularity, r.PosterPath))
            .ToList() ?? [];
    }

    public async Task<Film?> GetDetailsAsync(TmdbId id, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(
            $"movie/{id}?append_to_response=credits&language={options.Value.Language}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var d = await response.Content.ReadFromJsonAsync<MovieDetails>(Json, cancellationToken);
        if (d is null || string.IsNullOrWhiteSpace(d.Title))
        {
            return null;
        }

        return new Film(
            id,
            d.Title,
            d.OriginalTitle ?? d.Title,
            ParseYear(d.ReleaseDate),
            d.Runtime is > 0 ? d.Runtime : null,
            d.PosterPath,
            d.Genres.Select(g => g.Name),
            d.Credits?.Crew.Where(c => c.Job == "Director").Select(c => c.Name).Distinct() ?? [],
            d.ProductionCountries.Select(c => c.Iso31661),
            clock.GetUtcNow(),
            d.Overview);
    }

    public async Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(CancellationToken cancellationToken)
    {
        var language = options.Value.Language;
        return await cache.GetOrCreateAsync($"tmdb:genres:{language}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = GenreCacheDuration;
            var list = await http.GetFromJsonAsync<GenreList>($"genre/movie/list?language={language}", Json, cancellationToken);
            return (IReadOnlyList<CatalogGenre>)(list?.Genres.Select(g => new CatalogGenre(g.Id, g.Name)).ToList() ?? []);
        }) ?? [];
    }

    public Task<IReadOnlyList<CatalogFilm>> DiscoverAsync(DiscoverQuery query, int page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var inv = CultureInfo.InvariantCulture;
        var url = new System.Text.StringBuilder("discover/movie?include_adult=false&include_video=false")
            .Append(inv, $"&language={options.Value.Language}&page={page}")
            .Append(query.Sort == DiscoverSort.Rating ? "&sort_by=vote_average.desc" : "&sort_by=popularity.desc")
            .Append(inv, $"&vote_count.gte={query.MinVoteCount}");

        if (query.GenreId is { } genre) url.Append(inv, $"&with_genres={genre}");
        if (query.FromYear is { } from) url.Append(inv, $"&primary_release_date.gte={from:D4}-01-01");
        if (query.ToYear is { } to) url.Append(inv, $"&primary_release_date.lte={to:D4}-12-31");
        if (query.OriginCountry is { } country) url.Append(inv, $"&with_origin_country={Uri.EscapeDataString(country)}");
        if (query.MinRuntime is { } min) url.Append(inv, $"&with_runtime.gte={min}");
        if (query.MaxRuntime is { } max) url.Append(inv, $"&with_runtime.lte={max}");
        if (query.ReleaseTypes is { Count: > 0 } types)
        {
            // Dates propres au type de sortie (salles, numérique…), « | » = OU ; sans « region », tous les pays comptent.
            url.Append(inv, $"&with_release_type={string.Join("%7C", types.Select(t => (int)t))}");
            if (query.ReleaseInMyRegionOnly) url.Append(inv, $"&region={options.Value.WatchRegion}");
            if (query.ReleasedFrom is { } released) url.Append(inv, $"&release_date.gte={released:yyyy-MM-dd}");
            if (query.ReleasedTo is { } until) url.Append(inv, $"&release_date.lte={until:yyyy-MM-dd}");
        }
        else
        {
            if (query.ReleasedFrom is { } released) url.Append(inv, $"&primary_release_date.gte={released:yyyy-MM-dd}");
            if (query.ReleasedTo is { } until) url.Append(inv, $"&primary_release_date.lte={until:yyyy-MM-dd}");
        }

        return GetListAsync(url.ToString(), cancellationToken);
    }

    public Task<IReadOnlyList<CatalogFilm>> GetRecommendationsAsync(TmdbId id, CancellationToken cancellationToken) =>
        GetListAsync($"movie/{id}/recommendations?language={options.Value.Language}&page=1", cancellationToken);

    public async Task<FilmExtras?> GetExtrasAsync(TmdbId id, CancellationToken cancellationToken)
    {
        var language = options.Value.Language;
        var url = $"movie/{id}?append_to_response=credits,videos&include_video_language={language[..2]},en&language={language}";
        if (cache.TryGetValue(url, out FilmExtras? cached))
        {
            return cached;
        }

        using var response = await http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var d = await response.Content.ReadFromJsonAsync<MovieExtras>(Json, cancellationToken);
        if (d is null)
        {
            return null;
        }

        // Bande-annonce : YouTube uniquement (lecteur intégré), officielle et dans la langue de l'interface de préférence.
        var trailer = (d.Videos?.Results ?? [])
            .Where(v => v.Site == "YouTube" && v.Type is "Trailer" or "Teaser" && IsYoutubeKey(v.Key))
            .OrderByDescending(v => v.Iso6391 == language[..2])
            .ThenByDescending(v => v.Type == "Trailer")
            .ThenByDescending(v => v.Official)
            .FirstOrDefault();

        var extras = new FilmExtras(
            string.IsNullOrWhiteSpace(d.Tagline) ? null : d.Tagline,
            d.BackdropPath,
            d.VoteAverage,
            d.VoteCount,
            [.. (d.Credits?.Cast ?? []).OrderBy(c => c.Order).Take(CastSize).Select(c => new CastMember(c.Id, c.Name, c.Character, c.ProfilePath))],
            trailer?.Key,
            [.. (d.Credits?.Crew ?? []).Where(c => c.Job == "Director").DistinctBy(c => c.Id).Select(c => new PersonRef(c.Id, c.Name))]);

        cache.Set(url, extras, ExtrasCacheDuration);
        return extras;
    }

    public async Task<WatchAvailability> GetWatchProvidersAsync(TmdbId id, CancellationToken cancellationToken)
    {
        var region = options.Value.WatchRegion;
        return await cache.GetOrCreateAsync($"tmdb:providers:{id}:{region}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ExtrasCacheDuration;
            using var response = await http.GetAsync($"movie/{id}/watch/providers", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return WatchAvailability.None;
            }

            response.EnsureSuccessStatusCode();
            var d = await response.Content.ReadFromJsonAsync<ProvidersResponse>(Json, cancellationToken);
            if (d?.Results is null || !d.Results.TryGetValue(region, out var offers))
            {
                return WatchAvailability.None;
            }

            static IReadOnlyList<WatchProvider> Map(List<ProviderItem>? items) =>
                [.. (items ?? []).OrderBy(p => p.DisplayPriority).Select(p => new WatchProvider(p.ProviderId, p.ProviderName, p.LogoPath))];

            return new WatchAvailability(
                Uri.TryCreate(offers.Link, UriKind.Absolute, out var link) && link.Scheme == Uri.UriSchemeHttps ? offers.Link : null,
                Map(offers.Flatrate),
                Map(offers.Rent),
                Map(offers.Buy));
        }) ?? WatchAvailability.None;
    }

    public async Task<IReadOnlyList<WatchProvider>> GetProvidersAsync(CancellationToken cancellationToken)
    {
        var region = options.Value.WatchRegion;
        var language = options.Value.Language;
        return await cache.GetOrCreateAsync($"tmdb:provider-list:{region}:{language}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = GenreCacheDuration;
            var list = await http.GetFromJsonAsync<ProviderList>(
                $"watch/providers/movie?watch_region={region}&language={language}", Json, cancellationToken);
            return (IReadOnlyList<WatchProvider>)[.. (list?.Results ?? [])
                .OrderBy(p => p.DisplayPriorities?.GetValueOrDefault(region) ?? p.DisplayPriority)
                .Select(p => new WatchProvider(p.ProviderId, p.ProviderName, p.LogoPath))];
        }) ?? [];
    }

    public async Task<PersonDetails?> GetPersonAsync(int personId, CancellationToken cancellationToken)
    {
        var language = options.Value.Language;
        var url = $"person/{personId}?append_to_response=movie_credits&language={language}";
        if (cache.TryGetValue(url, out PersonDetails? cached))
        {
            return cached;
        }

        using var response = await http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var d = await response.Content.ReadFromJsonAsync<PersonResponse>(Json, cancellationToken);
        if (d is null || string.IsNullOrWhiteSpace(d.Name))
        {
            return null;
        }

        var genres = (await GetGenresAsync(cancellationToken)).ToDictionary(g => g.Id, g => g.Name);
        CatalogFilm ToFilm(PersonCreditItem c) => new(
            new TmdbId(c.Id),
            c.Title!,
            c.OriginalTitle ?? c.Title!,
            ParseYear(c.ReleaseDate),
            c.PosterPath,
            [.. (c.GenreIds ?? []).Select(g => genres.GetValueOrDefault(g)).OfType<string>()],
            c.VoteAverage,
            c.VoteCount,
            c.Popularity);

        var credits = (d.MovieCredits?.Cast ?? [])
            .Where(c => c.Id > 0 && !string.IsNullOrWhiteSpace(c.Title))
            .Select(c => new PersonCredit(ToFilm(c), string.IsNullOrWhiteSpace(c.Character) ? null : c.Character, false))
            .Concat((d.MovieCredits?.Crew ?? [])
                .Where(c => c.Id > 0 && c.Job == "Director" && !string.IsNullOrWhiteSpace(c.Title))
                .Select(c => new PersonCredit(ToFilm(c), "Réalisation", true)))
            .ToList();

        var person = new PersonDetails(
            d.Id,
            d.Name,
            string.IsNullOrWhiteSpace(d.Biography) ? null : d.Biography,
            d.ProfilePath,
            d.KnownForDepartment,
            d.Birthday,
            d.PlaceOfBirth,
            credits);

        cache.Set(url, person, ExtrasCacheDuration);
        return person;
    }

    private static bool IsYoutubeKey(string? key) =>
        key is { Length: > 0 and <= 20 } && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public async Task<IReadOnlyList<ReleaseDate>> GetReleaseDatesAsync(TmdbId id, CancellationToken cancellationToken)
    {
        var region = options.Value.WatchRegion;
        return await cache.GetOrCreateAsync($"tmdb:releases:{id}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ExtrasCacheDuration;
            using var response = await http.GetAsync($"movie/{id}/release_dates", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return [];
            }

            response.EnsureSuccessStatusCode();
            var d = await response.Content.ReadFromJsonAsync<ReleaseDatesResponse>(Json, cancellationToken);
            return (IReadOnlyList<ReleaseDate>)[.. (d?.Results ?? [])
                .Where(c => c.Iso31661 is { Length: 2 })
                .SelectMany(c => (c.ReleaseDates ?? []).Select(r => (Country: c.Iso31661.ToUpperInvariant(), Item: r)))
                .Where(x => Enum.IsDefined((ReleaseType)x.Item.Type) && x.Item.ReleaseDate is { Length: >= 10 })
                .Select(x => (x.Country, Type: (ReleaseType)x.Item.Type, Ok: DateOnly.TryParseExact(x.Item.ReleaseDate![..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date), Date: date))
                .Where(x => x.Ok)
                .Select(x => new ReleaseDate(x.Type, x.Date, x.Country, string.Equals(x.Country, region, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(r => r.Date)];
        }) ?? [];
    }

    private async Task<IReadOnlyList<CatalogFilm>> GetListAsync(string url, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(url, out IReadOnlyList<CatalogFilm>? cached) && cached is not null)
        {
            return cached;
        }

        var genres = (await GetGenresAsync(cancellationToken)).ToDictionary(g => g.Id, g => g.Name);
        var page = await http.GetFromJsonAsync<ListPage>(url, Json, cancellationToken);
        IReadOnlyList<CatalogFilm> films = page?.Results
            .Where(r => r.Id > 0 && !string.IsNullOrWhiteSpace(r.Title))
            .Select(r => new CatalogFilm(
                new TmdbId(r.Id),
                r.Title!,
                r.OriginalTitle ?? r.Title!,
                ParseYear(r.ReleaseDate),
                r.PosterPath,
                [.. (r.GenreIds ?? []).Select(g => genres.GetValueOrDefault(g)).OfType<string>()],
                r.VoteAverage,
                r.VoteCount,
                r.Popularity))
            .ToList() ?? [];

        cache.Set(url, films, ListCacheDuration);
        return films;
    }

    private static int? ParseYear(string? releaseDate) =>
        releaseDate is { Length: >= 4 } && int.TryParse(releaseDate.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var y)
            ? y
            : null;

    // --- DTO TMDB (seulement les champs utilisés) ---

    private sealed record SearchPage(List<SearchResult> Results);

    private sealed record SearchResult(int Id, string? Title, string? OriginalTitle, string? ReleaseDate, double Popularity, string? PosterPath);

    private sealed record GenreList(List<GenreItem> Genres);

    private sealed record GenreItem(int Id, string Name);

    private sealed record ListPage(List<ListResult> Results);

    private sealed record ListResult(
        int Id,
        string? Title,
        string? OriginalTitle,
        string? ReleaseDate,
        string? PosterPath,
        List<int>? GenreIds,
        double VoteAverage,
        int VoteCount,
        double Popularity);

    private sealed record MovieDetails(
        string? Title,
        string? OriginalTitle,
        string? ReleaseDate,
        int? Runtime,
        string? PosterPath,
        string? Overview,
        List<NamedItem> Genres,
        List<Country> ProductionCountries,
        Credits? Credits);

    private sealed record NamedItem(string Name);

    private sealed record Country([property: System.Text.Json.Serialization.JsonPropertyName("iso_3166_1")] string Iso31661);

    private sealed record Credits(List<CrewMember> Crew);

    private sealed record CrewMember(string Name, string Job);

    private sealed record MovieExtras(
        string? Tagline,
        string? BackdropPath,
        double VoteAverage,
        int VoteCount,
        ExtrasCredits? Credits,
        VideoList? Videos);

    private sealed record ExtrasCredits(List<CastItem> Cast, List<ExtrasCrewItem>? Crew);

    private sealed record CastItem(int Id, string Name, string? Character, string? ProfilePath, int Order);

    private sealed record ExtrasCrewItem(int Id, string Name, string? Job);

    private sealed record PersonResponse(
        int Id,
        string? Name,
        string? Biography,
        string? ProfilePath,
        string? KnownForDepartment,
        string? Birthday,
        string? PlaceOfBirth,
        PersonCredits? MovieCredits);

    private sealed record PersonCredits(List<PersonCreditItem>? Cast, List<PersonCreditItem>? Crew);

    private sealed record PersonCreditItem(
        int Id,
        string? Title,
        string? OriginalTitle,
        string? ReleaseDate,
        string? PosterPath,
        List<int>? GenreIds,
        double VoteAverage,
        int VoteCount,
        double Popularity,
        string? Character,
        string? Job);

    private sealed record VideoList(List<VideoItem> Results);

    private sealed record VideoItem(
        string? Key,
        string? Site,
        string? Type,
        bool Official,
        [property: System.Text.Json.Serialization.JsonPropertyName("iso_639_1")] string? Iso6391);

    private sealed record ReleaseDatesResponse(List<ReleaseCountry>? Results);

    private sealed record ReleaseCountry(
        [property: System.Text.Json.Serialization.JsonPropertyName("iso_3166_1")] string Iso31661,
        List<ReleaseItem>? ReleaseDates);

    private sealed record ReleaseItem(int Type, string? ReleaseDate);

    private sealed record ProvidersResponse(Dictionary<string, RegionOffers>? Results);

    private sealed record RegionOffers(string? Link, List<ProviderItem>? Flatrate, List<ProviderItem>? Rent, List<ProviderItem>? Buy);

    private sealed record ProviderItem(int ProviderId, string ProviderName, string? LogoPath, int DisplayPriority);

    private sealed record ProviderList(List<ProviderListItem> Results);

    private sealed record ProviderListItem(
        int ProviderId,
        string ProviderName,
        string? LogoPath,
        int DisplayPriority,
        Dictionary<string, int>? DisplayPriorities);
}
