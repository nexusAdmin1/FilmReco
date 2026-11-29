using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmReco.Api.Tests.Import;

namespace FilmReco.Api.Tests.MyFilms;

/// <summary>Fiche détaillée, marques (à voir / pas pour moi / déjà vu), watchlist, plateformes, réimport.</summary>
public class MyFilmsEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public MyFilmsEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Details_explain_the_score_and_list_where_to_watch()
    {
        await ImportAsync(LetterboxdZip.Default());

        var film = await _client.GetFromJsonAsync<DetailsDto>("/api/films/1001", Ct);

        Assert.Equal("Collateral", film!.Title);
        Assert.Equal("abc123", film.TrailerYoutubeKey);
        Assert.NotEmpty(film.Cast);
        Assert.Equal("Netflix", Assert.Single(film.Availability.Subscription).Name);
        Assert.True(film.Breakdown.Single(b => b.Dimension == "director").Points > 0);
        Assert.Equal(film.Score, 50 + film.Breakdown.Sum(b => b.Points), 0.6);
        Assert.Null(film.Library.Mark);
    }

    [Fact]
    public async Task Unknown_film_returns_404()
    {
        var response = await _client.GetAsync("/api/films/999999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task To_watch_moves_a_film_from_suggestions_to_the_watchlist()
    {
        await ImportAsync(LetterboxdZip.Default());
        Assert.Contains(await SuggestionIdsAsync(), id => id == 1001);

        await MarkAsync(1001, new { mark = "toWatch" });

        Assert.DoesNotContain(await SuggestionIdsAsync(), id => id == 1001);
        var watchlist = await _client.GetFromJsonAsync<List<FilmDto>>("/api/watchlist", Ct);
        Assert.Equal([1001, 496243], watchlist!.Select(f => f.TmdbId).Order());
        Assert.Equal("toWatch", watchlist!.Single(f => f.TmdbId == 1001).Mark);
        Assert.Equal("toWatch", (await _client.GetFromJsonAsync<DetailsDto>("/api/films/1001", Ct))!.Library.Mark);

        (await _client.DeleteAsync("/api/films/1001/mark", Ct)).EnsureSuccessStatusCode();
        Assert.Contains(await SuggestionIdsAsync(), id => id == 1001);
    }

    [Fact]
    public async Task Not_interested_and_seen_films_are_never_proposed()
    {
        await ImportAsync(LetterboxdZip.Default());

        await MarkAsync(1004, new { mark = "notInterested" });
        await MarkAsync(1003, new { mark = "seen", rating = 4.5 });

        var suggestions = await SuggestionIdsAsync();
        Assert.DoesNotContain(1004, suggestions);
        Assert.DoesNotContain(1003, suggestions);
        var search = await _client.GetFromJsonAsync<List<FilmDto>>("/api/search?decade=1990&country=jp", Ct);
        Assert.Empty(search!);
    }

    [Theory]
    [InlineData("{\"mark\":\"bof\"}")]
    [InlineData("{\"mark\":\"toWatch\",\"rating\":4}")]
    [InlineData("{\"mark\":\"seen\",\"rating\":4.2}")]
    public async Task Invalid_mark_is_rejected(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PutAsync("/api/films/1001/mark", content, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_my_platforms_keeps_films_available_on_my_subscriptions()
    {
        await ImportAsync(LetterboxdZip.Default());

        var settings = await _client.GetFromJsonAsync<PlatformsDto>("/api/settings/platforms", Ct);
        Assert.Equal(3, settings!.Available.Count);
        Assert.Empty(settings.Selected);

        (await _client.PutAsJsonAsync("/api/settings/platforms", new { providerIds = (int[])[8] }, Ct)).EnsureSuccessStatusCode();

        var all = await SuggestionIdsAsync();
        var mine = await SuggestionIdsAsync("?onlyMyPlatforms=true");
        Assert.True(all.Count > 1);
        Assert.Equal([1001], mine);

        var unknown = await _client.PutAsJsonAsync("/api/settings/platforms", new { providerIds = (int[])[999] }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
    }

    [Fact]
    public async Task Similar_films_exclude_watched_ones()
    {
        await ImportAsync(LetterboxdZip.Default());

        var similar = await _client.GetFromJsonAsync<List<FilmDto>>("/api/films/949/similar", Ct);

        Assert.Equal([1001, 1002, 1004], similar!.Select(f => f.TmdbId).Order());
        Assert.All(similar!, f => Assert.Contains("Heat", f.SimilarTo));
    }

    [Fact]
    public async Task Reimport_reports_what_changed_and_syncs_the_watchlist()
    {
        var first = await ImportAsync(LetterboxdZip.Default());
        Assert.True(first.IsFirstImport);

        var second = await ImportAsync(LetterboxdZip.Create(
            ("watched.csv", LetterboxdZip.Watched + "\n2024-01-01,Thief,1981,https://boxd.it/fff"),
            ("ratings.csv", LetterboxdZip.Ratings + "\n2024-01-01,Thief,1981,https://boxd.it/fff,4"),
            ("watchlist.csv", "Date,Name,Year,Letterboxd URI\n")));

        Assert.False(second.IsFirstImport);
        Assert.Equal(1, second.NewFilms);
        Assert.Equal(1, second.NewlyWatched);
        Assert.Equal(1, second.NewRatings);
        Assert.Equal(1, second.RemovedFromWatchlist);
        Assert.Equal(0, second.AddedToWatchlist);
    }

    private async Task MarkAsync(int id, object body) =>
        (await _client.PutAsJsonAsync($"/api/films/{id}/mark", body, Ct)).EnsureSuccessStatusCode();

    private async Task<List<int>> SuggestionIdsAsync(string query = "")
    {
        var view = await _client.GetFromJsonAsync<SuggestionsDto>("/api/suggestions" + query, Ct);
        return [.. view!.Films.Select(f => f.TmdbId)];
    }

    private async Task<ImportDto> ImportAsync(byte[] zip)
    {
        using var content = new ByteArrayContent(zip);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        var response = await _client.PostAsync("/api/import", content, Ct);
        response.EnsureSuccessStatusCode();
        var summary = (await response.Content.ReadFromJsonAsync<ImportDto>(Ct))!;
        for (var i = 0; i < 100; i++)
        {
            var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
            if (status!.Pending == 0) return summary;
            await Task.Delay(50, Ct);
        }

        throw new TimeoutException();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed record StatusDto(int Pending);

    private sealed record ImportDto(int NewFilms, int NewlyWatched, int NewRatings, int AddedToWatchlist, int RemovedFromWatchlist, bool IsFirstImport);

    private sealed record SuggestionsDto(List<FilmDto> Films);

    private sealed record FilmDto(int TmdbId, string? Mark, List<string> SimilarTo);

    private sealed record ProviderDto(int Id, string Name);

    private sealed record AvailabilityDto(List<ProviderDto> Subscription);

    private sealed record BreakdownDto(string Dimension, double Points);

    private sealed record LibraryDto(string? Mark);

    private sealed record CastDto(string Name);

    private sealed record DetailsDto(
        string Title,
        double Score,
        string? TrailerYoutubeKey,
        List<CastDto> Cast,
        AvailabilityDto Availability,
        List<BreakdownDto> Breakdown,
        LibraryDto Library);

    private sealed record PlatformsDto(List<ProviderDto> Available, List<int> Selected);
}
