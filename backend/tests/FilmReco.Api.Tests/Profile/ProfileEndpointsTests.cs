using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmReco.Api.Tests.Import;

namespace FilmReco.Api.Tests.Profile;

public class ProfileEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProfileEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Profile_is_empty_before_any_import()
    {
        var profile = await _client.GetFromJsonAsync<ProfileDto>("/api/profile", Ct);

        Assert.Equal(0, profile!.Summary.FilmCount);
        Assert.Empty(profile.Genres);
        Assert.Equal(10, profile.Summary.RatingHistogram.Count);
    }

    [Fact]
    public async Task Profile_reflects_watched_and_rated_films_only()
    {
        // Heat (4,5), Spirited Away (5), Dune 1984 (vu, non noté) ; Parasite est seulement dans la watchlist.
        using var content = new ByteArrayContent(LetterboxdZip.Default());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        (await _client.PostAsync("/api/import", content, Ct)).EnsureSuccessStatusCode();
        await WaitForMatchingAsync();

        var profile = await _client.GetFromJsonAsync<ProfileDto>("/api/profile", Ct);

        Assert.Equal(3, profile!.Summary.FilmCount);
        Assert.Equal(2, profile.Summary.RatedCount);
        Assert.Equal(4.75, profile.Summary.AverageRating);
        Assert.Equal(1, profile.Summary.RatingHistogram.Single(b => b.Rating == 5).Count);
        Assert.DoesNotContain(profile.Genres, g => g.Key == "Thriller" && g.FilmCount > 1);
        Assert.Contains(profile.Genres, g => g.Key == "Animation");
        Assert.Equal(["1980", "1990", "2000"], profile.Decades.Select(d => d.Key));
        Assert.Equal(["Spirited Away", "Heat"], profile.Favorites.Select(f => f.Title));
        Assert.Empty(profile.Directors); // aucun réalisateur avec 2 films
    }

    private async Task WaitForMatchingAsync()
    {
        for (var i = 0; i < 100; i++)
        {
            var status = await _client.GetFromJsonAsync<StatusDto>("/api/import/status", Ct);
            if (status!.Pending == 0)
            {
                return;
            }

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

    private sealed record ProfileDto(
        SummaryDto Summary,
        List<WeightDto> Genres,
        List<WeightDto> Directors,
        List<WeightDto> Decades,
        List<WeightDto> Countries,
        List<WeightDto> Runtimes,
        List<FavoriteDto> Favorites);

    private sealed record SummaryDto(int FilmCount, int RatedCount, double? AverageRating, List<BucketDto> RatingHistogram);

    private sealed record BucketDto(double Rating, int Count);

    private sealed record WeightDto(string Key, int FilmCount, double? AverageRating, double Affinity);

    private sealed record FavoriteDto(int TmdbId, string Title, double Rating);
}
