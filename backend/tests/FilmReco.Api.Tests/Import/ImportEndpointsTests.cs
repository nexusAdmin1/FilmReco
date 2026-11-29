using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FilmReco.Api.Tests.Import;

public class ImportEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public ImportEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_matches_films_and_lists_the_unmatched_ones()
    {
        var summary = await ImportAsync(LetterboxdZip.Default());

        Assert.Equal(5, summary.FilmsInExport);
        Assert.Equal(5, summary.NewFilms);

        var status = await WaitForMatchingAsync();
        Assert.Equal(new StatusDto(5, 0, 4, 1, 0), status);

        var unmatched = await _client.GetFromJsonAsync<List<UnmatchedDto>>("/api/library/unmatched", Ct);
        var single = Assert.Single(unmatched!);
        Assert.Equal("Un film introuvable", single.Title);
        Assert.Equal(1999, single.Year);
    }

    [Fact]
    public async Task Unmatched_film_can_be_matched_by_hand()
    {
        await ImportAsync(LetterboxdZip.Default());
        await WaitForMatchingAsync();
        var entry = (await _client.GetFromJsonAsync<List<UnmatchedDto>>("/api/library/unmatched", Ct))!.Single();

        var search = await _client.GetFromJsonAsync<List<SearchDto>>("/api/films/search?query=dune", Ct);
        Assert.Equal(2, search!.Count);

        var response = await _client.PutAsJsonAsync($"/api/library/{entry.Id}/match", new { tmdbId = 438631 }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
        Assert.Equal(0, status!.Unmatched);
        Assert.Equal(5, status.Matched);
    }

    [Fact]
    public async Task Unmatched_film_can_be_ignored()
    {
        await ImportAsync(LetterboxdZip.Default());
        await WaitForMatchingAsync();
        var entry = (await _client.GetFromJsonAsync<List<UnmatchedDto>>("/api/library/unmatched", Ct))!.Single();

        var response = await _client.PostAsync($"/api/library/{entry.Id}/ignore", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
        Assert.Equal(1, status!.Ignored);
        Assert.Equal(0, status.Unmatched);
    }

    [Fact]
    public async Task Manual_match_with_unknown_tmdb_film_is_a_bad_request()
    {
        await ImportAsync(LetterboxdZip.Default());
        await WaitForMatchingAsync();
        var entry = (await _client.GetFromJsonAsync<List<UnmatchedDto>>("/api/library/unmatched", Ct))!.Single();

        var response = await _client.PutAsJsonAsync($"/api/library/{entry.Id}/match", new { tmdbId = 123456789 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Manual_match_on_unknown_entry_is_not_found()
    {
        var response = await _client.PutAsJsonAsync($"/api/library/{Guid.NewGuid()}/match", new { tmdbId = 949 }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reimport_does_not_duplicate_films()
    {
        await ImportAsync(LetterboxdZip.Default());
        await WaitForMatchingAsync();

        var second = await ImportAsync(LetterboxdZip.Default());

        Assert.Equal(0, second.NewFilms);
        Assert.Equal(5, second.UpdatedFilms);
        var status = await WaitForMatchingAsync();
        Assert.Equal(5, status.Total);
    }

    [Fact]
    public async Task Not_a_zip_is_rejected()
    {
        var response = await PostZipAsync("ceci n'est pas un zip"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Zip_without_letterboxd_files_is_rejected()
    {
        var zip = LetterboxdZip.Create(("notes.txt", "hello"), ("sub/watched.csv", LetterboxdZip.Watched));

        var response = await PostZipAsync(zip);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_content_type_is_rejected()
    {
        using var content = new StringContent("{}", MediaTypeHeaderValue.Parse("application/json"));

        var response = await _client.PostAsync("/api/import", content, Ct);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Oversized_csv_is_rejected()
    {
        using var factory = new FilmRecoApiFactory();
        using var client = factory
            .WithWebHostBuilder(b => b.UseSetting("LetterboxdImport:MaxEntryBytes", "1000"))
            .CreateClient();
        var bigCsv = "Date,Name,Year,Letterboxd URI\n" + string.Concat(Enumerable.Repeat("2023-01-01,Heat,1995,https://boxd.it/a\n", 200));
        using var content = new ByteArrayContent(LetterboxdZip.Create(("watched.csv", bigCsv)));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");

        var response = await client.PostAsync("/api/import", content, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_validates_its_parameters()
    {
        var response = await _client.GetAsync("/api/films/search?query=%20&year=1700", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<ImportSummaryDto> ImportAsync(byte[] zip)
    {
        var response = await PostZipAsync(zip);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ImportSummaryDto>(Ct))!;
    }

    private async Task<HttpResponseMessage> PostZipAsync(byte[] zip)
    {
        using var content = new ByteArrayContent(zip);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        return await _client.PostAsync("/api/import", content, Ct);
    }

    private async Task<StatusDto> WaitForMatchingAsync()
    {
        for (var i = 0; i < 100; i++)
        {
            var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
            if (status!.Pending == 0)
            {
                return status;
            }

            await Task.Delay(50, Ct);
        }

        throw new TimeoutException("Le rapprochement TMDB ne s'est pas terminé.");
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed record ImportSummaryDto(int FilmsInExport, int NewFilms, int UpdatedFilms);

    private sealed record StatusDto(int Total, int Pending, int Matched, int Unmatched, int Ignored);

    private sealed record UnmatchedDto(Guid Id, string Title, int? Year, decimal? Rating, bool Watched, bool InWatchlist);

    private sealed record SearchDto(int TmdbId, string Title, int? Year);
}
