using System.Net;
using System.Text;
using FilmReco.Application.Abstractions;
using FilmReco.Domain.Films;
using Microsoft.Extensions.Caching.Memory;
using FilmReco.Infrastructure.Tmdb;
using Microsoft.Extensions.Options;

namespace FilmReco.Api.Tests.Tmdb;

public class TmdbFilmCatalogTests
{
    private const string DetailsJson = """
        {
          "id": 949, "title": "Heat", "original_title": "Heat", "release_date": "1995-12-15",
          "runtime": 170, "poster_path": "/heat.jpg",
          "genres": [ { "id": 80, "name": "Crime" }, { "id": 53, "name": "Thriller" } ],
          "production_countries": [ { "iso_3166_1": "US", "name": "United States of America" } ],
          "credits": { "crew": [
            { "name": "Michael Mann", "job": "Director" },
            { "name": "Michael Mann", "job": "Director" },
            { "name": "Dante Spinotti", "job": "Director of Photography" }
          ] }
        }
        """;

    private const string SearchJson = """
        { "page": 1, "results": [
          { "id": 949, "title": "Heat", "original_title": "Heat", "release_date": "1995-12-15", "popularity": 40.1, "poster_path": "/heat.jpg" },
          { "id": 0, "title": "invalide" },
          { "id": 12, "title": "Heat", "original_title": "Heat", "release_date": "", "popularity": 1.0 }
        ] }
        """;

    [Fact]
    public async Task Details_are_mapped_to_a_film()
    {
        var (catalog, handler) = Create(_ => Json(DetailsJson), apiKey: "abc123");

        var film = await catalog.GetDetailsAsync(new TmdbId(949), TestContext.Current.CancellationToken);

        Assert.NotNull(film);
        Assert.Equal("Heat", film.Title);
        Assert.Equal(1995, film.Year);
        Assert.Equal(170, film.RuntimeMinutes);
        Assert.Equal(["Crime", "Thriller"], film.Genres);
        Assert.Equal(["Michael Mann"], film.Directors);
        Assert.Equal(["US"], film.Countries);
        Assert.Contains("api_key=abc123", handler.LastRequest!.RequestUri!.Query, StringComparison.Ordinal);
        Assert.Contains("language=fr-FR", handler.LastRequest.RequestUri.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_film_returns_null()
    {
        var (catalog, _) = Create(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        Assert.Null(await catalog.GetDetailsAsync(new TmdbId(1), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Search_maps_results_and_skips_invalid_ones()
    {
        var (catalog, handler) = Create(_ => Json(SearchJson), apiKey: "eyJhbGciOi.jwt.token");

        var results = await catalog.SearchAsync("Heat & co", 1995, TestContext.Current.CancellationToken);

        Assert.Equal(2, results.Count);
        Assert.Equal(1995, results[0].Year);
        Assert.Null(results[1].Year);
        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization?.Scheme);
        Assert.Contains("primary_release_year=1995", handler.LastRequest.RequestUri!.Query, StringComparison.Ordinal);
        Assert.Contains("query=Heat%20%26%20co", handler.LastRequest.RequestUri.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_api_key_gives_a_clear_error()
    {
        var (catalog, _) = Create(_ => Json(SearchJson), apiKey: "");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => catalog.SearchAsync("Heat", null, TestContext.Current.CancellationToken));
        Assert.Contains("user-secrets", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Discover_builds_the_query_and_maps_genre_names()
    {
        var (catalog, handler) = Create(request => request.RequestUri!.AbsolutePath.EndsWith("/genre/movie/list", StringComparison.Ordinal)
            ? Json("""{ "genres": [ { "id": 80, "name": "Crime" }, { "id": 53, "name": "Thriller" } ] }""")
            : Json("""{ "results": [ { "id": 949, "title": "Heat", "release_date": "1995-12-15", "genre_ids": [80, 53, 999], "vote_average": 7.9, "vote_count": 7000, "popularity": 40 } ] }"""));

        var films = await catalog.DiscoverAsync(
            new DiscoverQuery(GenreId: 80, FromYear: 1990, ToYear: 1999, OriginCountry: "US", MinRuntime: 90, MaxRuntime: 180, MinVoteCount: 100),
            2,
            TestContext.Current.CancellationToken);

        var heat = Assert.Single(films);
        Assert.Equal(["Crime", "Thriller"], heat.Genres);
        Assert.Equal(7.9, heat.VoteAverage);
        var query = handler.LastRequest!.RequestUri!.Query;
        Assert.Contains("with_genres=80", query, StringComparison.Ordinal);
        Assert.Contains("primary_release_date.gte=1990-01-01", query, StringComparison.Ordinal);
        Assert.Contains("primary_release_date.lte=1999-12-31", query, StringComparison.Ordinal);
        Assert.Contains("with_origin_country=US", query, StringComparison.Ordinal);
        Assert.Contains("with_runtime.gte=90", query, StringComparison.Ordinal);
        Assert.Contains("page=2", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Discover_can_filter_on_exact_release_dates()
    {
        var (catalog, handler) = Create(request => request.RequestUri!.AbsolutePath.EndsWith("/genre/movie/list", StringComparison.Ordinal)
            ? Json("""{ "genres": [] }""")
            : Json("""{ "results": [] }"""));

        await catalog.DiscoverAsync(
            new DiscoverQuery(ReleasedFrom: new DateOnly(2026, 6, 21), ReleasedTo: new DateOnly(2026, 11, 18)),
            1,
            TestContext.Current.CancellationToken);

        var query = handler.LastRequest!.RequestUri!.Query;
        Assert.Contains("primary_release_date.gte=2026-06-21", query, StringComparison.Ordinal);
        Assert.Contains("primary_release_date.lte=2026-11-18", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Discover_by_release_type_only_restricts_the_region_when_asked()
    {
        var (catalog, handler) = Create(request => request.RequestUri!.AbsolutePath.EndsWith("/genre/movie/list", StringComparison.Ordinal)
            ? Json("""{ "genres": [] }""")
            : Json("""{ "results": [] }"""));
        var ct = TestContext.Current.CancellationToken;

        await catalog.DiscoverAsync(new DiscoverQuery(ReleasedFrom: new DateOnly(2026, 12, 1), ReleaseTypes: [ReleaseType.Digital]), 1, ct);
        var digital = handler.LastRequest!.RequestUri!.Query;
        await catalog.DiscoverAsync(
            new DiscoverQuery(ReleasedFrom: new DateOnly(2026, 12, 1), ReleaseTypes: [ReleaseType.TheatricalLimited, ReleaseType.Theatrical], ReleaseInMyRegionOnly: true), 1, ct);
        var cinema = handler.LastRequest!.RequestUri!.Query;

        Assert.Contains("with_release_type=4", digital, StringComparison.Ordinal);
        Assert.Contains("&release_date.gte=2026-12-01", digital, StringComparison.Ordinal);
        Assert.DoesNotContain("region=", digital, StringComparison.Ordinal);
        Assert.Contains("with_release_type=2%7C3", cinema, StringComparison.Ordinal);
        Assert.Contains("region=FR", cinema, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Release_dates_cover_every_country()
    {
        var (catalog, _) = Create(_ => Json("""
            { "id": 1, "results": [
              { "iso_3166_1": "CA", "release_dates": [ { "type": 4, "release_date": "2026-12-05T00:00:00.000Z" } ] },
              { "iso_3166_1": "FR", "release_dates": [
                { "type": 3, "release_date": "2026-10-01T00:00:00.000Z" },
                { "type": 4, "release_date": "pas une date" },
                { "type": 42, "release_date": "2026-10-01T00:00:00.000Z" } ] }
            ] }
            """));

        var dates = await catalog.GetReleaseDatesAsync(new TmdbId(1), TestContext.Current.CancellationToken);

        Assert.Equal(2, dates.Count);
        Assert.Equal(new ReleaseDate(ReleaseType.Theatrical, new DateOnly(2026, 10, 1), "FR", true), dates[0]);
        Assert.Equal(new ReleaseDate(ReleaseType.Digital, new DateOnly(2026, 12, 5), "CA", false), dates[1]);
    }

    [Fact]
    public async Task Person_keeps_acting_roles_and_directing_credits_only()
    {
        var (catalog, handler) = Create(request => request.RequestUri!.AbsolutePath.EndsWith("/genre/movie/list", StringComparison.Ordinal)
            ? Json("""{ "genres": [ { "id": 80, "name": "Crime" } ] }""")
            : Json("""
                {
                  "id": 500, "name": "Michael Mann", "known_for_department": "Directing", "biography": "Né à Chicago.",
                  "movie_credits": {
                    "cast": [ { "id": 7, "title": "Caméo", "character": "Lui-même", "release_date": "2010-01-01", "genre_ids": [] } ],
                    "crew": [
                      { "id": 949, "title": "Heat", "job": "Director", "release_date": "1995-12-15", "genre_ids": [80], "vote_count": 7000 },
                      { "id": 949, "title": "Heat", "job": "Writer", "release_date": "1995-12-15", "genre_ids": [80] }
                    ]
                  }
                }
                """));

        var person = await catalog.GetPersonAsync(500, TestContext.Current.CancellationToken);

        Assert.Equal("Michael Mann", person!.Name);
        Assert.Equal("Directing", person.Department);
        Assert.Equal(2, person.Credits.Count);
        var heat = Assert.Single(person.Credits, c => c.AsDirector);
        Assert.Equal(["Crime"], heat.Film.Genres);    }

    [Fact]
    public async Task Extras_pick_a_youtube_trailer_and_the_main_cast()
    {
        var (catalog, _) = Create(_ => Json("""
            {
              "tagline": "", "backdrop_path": "/b.jpg", "vote_average": 7.6, "vote_count": 5000,
              "credits": { "cast": [ { "name": "Jamie Foxx", "character": "Max", "order": 1 }, { "name": "Tom Cruise", "character": "Vincent", "order": 0 } ] },
              "videos": { "results": [
                { "key": "vimeo1", "site": "Vimeo", "type": "Trailer", "official": true, "iso_639_1": "fr" },
                { "key": "en_trailer", "site": "YouTube", "type": "Trailer", "official": true, "iso_639_1": "en" },
                { "key": "fr_trailer", "site": "YouTube", "type": "Trailer", "official": false, "iso_639_1": "fr" },
                { "key": "<script>", "site": "YouTube", "type": "Trailer", "official": true, "iso_639_1": "fr" }
              ] }
            }
            """));

        var extras = await catalog.GetExtrasAsync(new TmdbId(1001), TestContext.Current.CancellationToken);

        Assert.Equal("fr_trailer", extras!.TrailerYoutubeKey);
        Assert.Null(extras.Tagline);
        Assert.Equal(["Tom Cruise", "Jamie Foxx"], extras.Cast.Select(c => c.Name));
    }

    [Fact]
    public async Task Watch_providers_are_read_for_the_configured_region()
    {
        var (catalog, _) = Create(_ => Json("""
            { "results": {
                "US": { "flatrate": [ { "provider_id": 15, "provider_name": "Hulu", "display_priority": 1 } ] },
                "FR": { "link": "https://www.themoviedb.org/movie/1001/watch?locale=FR",
                        "flatrate": [ { "provider_id": 8, "provider_name": "Netflix", "logo_path": "/n.jpg", "display_priority": 2 } ],
                        "rent": [ { "provider_id": 2, "provider_name": "Apple TV", "display_priority": 1 } ] }
            } }
            """));

        var offers = await catalog.GetWatchProvidersAsync(new TmdbId(1001), TestContext.Current.CancellationToken);

        Assert.Equal("Netflix", Assert.Single(offers.Subscription).Name);
        Assert.Equal("Apple TV", Assert.Single(offers.Rent).Name);
        Assert.Empty(offers.Buy);
        Assert.StartsWith("https://www.themoviedb.org/", offers.Link, StringComparison.Ordinal);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static (TmdbFilmCatalog, StubHandler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond, string apiKey = "key")
    {
        var options = Options.Create(new TmdbOptions { ApiKey = apiKey });
        var stub = new StubHandler(respond);
        var auth = new TmdbAuthHandler(options) { InnerHandler = stub };
        var http = new HttpClient(auth) { BaseAddress = options.Value.BaseUrl };
        return (new TmdbFilmCatalog(http, options, TimeProvider.System, new MemoryCache(new MemoryCacheOptions())), stub);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(respond(request));
        }
    }
}
