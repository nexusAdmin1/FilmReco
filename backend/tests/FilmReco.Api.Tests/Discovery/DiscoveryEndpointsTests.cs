using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmReco.Api.Tests.Import;

namespace FilmReco.Api.Tests.Discovery;

public class DiscoveryEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public DiscoveryEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Suggestions_say_when_profile_is_empty()
    {
        var view = await _client.GetFromJsonAsync<SuggestionsDto>("/api/suggestions", Ct);

        Assert.True(view!.ProfileIsEmpty);
        Assert.Empty(view.Films);
    }

    [Fact]
    public async Task Suggestions_exclude_watched_films_and_are_sorted_by_score()
    {
        await ImportAsync();

        var view = await _client.GetFromJsonAsync<SuggestionsDto>("/api/suggestions", Ct);

        Assert.False(view!.ProfileIsEmpty);
        Assert.NotEmpty(view.Films);
        Assert.DoesNotContain(view.Films, f => f.TmdbId is 949 or 129 or 841);
        Assert.Equal(view.Films.OrderByDescending(f => f.Score).Select(f => f.TmdbId), view.Films.Select(f => f.TmdbId));

        var collateral = view.Films.Single(f => f.TmdbId == 1001);
        Assert.Contains("Heat", collateral.SimilarTo);
        Assert.Contains(collateral.Reasons, r => r.Key == "Michael Mann");
        Assert.True(collateral.Score > view.Films.Single(f => f.TmdbId == 1004).Score);
    }

    [Fact]
    public async Task Search_filters_by_criteria_and_excludes_watched_films()
    {
        await ImportAsync();
        var genres = await _client.GetFromJsonAsync<List<GenreDto>>("/api/films/genres", Ct);
        var crime = genres!.Single(g => g.Name == "Crime").Id;

        var results = await _client.GetFromJsonAsync<List<FilmDto>>($"/api/search?genreId={crime}", Ct);

        Assert.Equal([1001, 1002], results!.Select(f => f.TmdbId).Order());
    }

    [Fact]
    public async Task Search_by_decade_and_country()
    {
        var results = await _client.GetFromJsonAsync<List<FilmDto>>("/api/search?decade=1990&country=jp", Ct);

        Assert.Equal([1003], results!.Select(f => f.TmdbId));
    }

    [Fact]
    public async Task Watchlist_films_are_flagged()
    {
        await ImportAsync();
        var genres = await _client.GetFromJsonAsync<List<GenreDto>>("/api/films/genres", Ct);
        var thriller = genres!.Single(g => g.Name == "Thriller").Id;

        var results = await _client.GetFromJsonAsync<List<FilmDto>>($"/api/search?genreId={thriller}", Ct);

        Assert.True(results!.Single(f => f.TmdbId == 496243).InWatchlist);
        Assert.False(results!.Single(f => f.TmdbId == 1001).InWatchlist);
    }

    [Theory]
    [InlineData("decade=1995")]
    [InlineData("country=FRA")]
    [InlineData("minRuntime=120&maxRuntime=90")]
    [InlineData("genreId=0")]
    public async Task Invalid_criteria_are_rejected(string query)
    {
        var response = await _client.GetAsync($"/api/search?{query}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task ImportAsync()
    {
        using var content = new ByteArrayContent(LetterboxdZip.Default());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        (await _client.PostAsync("/api/import", content, Ct)).EnsureSuccessStatusCode();
        for (var i = 0; i < 100; i++)
        {
            var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
            if (status!.Pending == 0) return;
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

    private sealed record GenreDto(int Id, string Name);

    private sealed record SuggestionsDto(bool ProfileIsEmpty, List<FilmDto> Films);

    private sealed record FilmDto(int TmdbId, string Title, double Score, bool InWatchlist, List<string> SimilarTo, List<ReasonDto> Reasons);

    private sealed record ReasonDto(string Dimension, string Key);
}
