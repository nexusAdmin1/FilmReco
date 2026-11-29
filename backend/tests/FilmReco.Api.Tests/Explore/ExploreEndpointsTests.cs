using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmReco.Api.Tests.Import;
using FilmReco.Application.Abstractions;

namespace FilmReco.Api.Tests.Explore;

/// <summary>Pages personne, pépites, nouveautés, statistiques et soirée à deux.</summary>
public class ExploreEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public ExploreEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly byte[] FriendZip = LetterboxdZip.Create(
        ("watched.csv", """
            Date,Name,Year,Letterboxd URI
            2024-01-02,Collateral,2004,https://boxd.it/f1
            2024-02-03,Princess Mononoke,1997,https://boxd.it/f2
            2024-03-04,Scary Night,2015,https://boxd.it/f3
            """),
        ("ratings.csv", """
            Date,Name,Year,Letterboxd URI,Rating
            2024-01-02,Collateral,2004,https://boxd.it/f1,5
            2024-02-03,Princess Mononoke,1997,https://boxd.it/f2,4.5
            2024-03-04,Scary Night,2015,https://boxd.it/f3,1
            """));

    [Fact]
    public async Task Director_page_separates_seen_films_from_films_to_discover()
    {
        _factory.Catalog.Person(500, "Michael Mann", "Directing", (949, true), (1001, true), (1002, true));
        await ImportAsync(LetterboxdZip.Default());

        var person = await _client.GetFromJsonAsync<PersonDto>("/api/people/500", Ct);

        Assert.Equal("Michael Mann", person!.Name);
        Assert.Equal("directing", person.Department);
        var heat = Assert.Single(person.Seen);
        Assert.Equal(949, heat.TmdbId);
        Assert.Equal(4.5m, heat.MyRating);
        Assert.Equal([1001, 1002], person.ToDiscover.Select(f => f.TmdbId).Order());
    }

    [Fact]
    public async Task Film_details_link_directors_to_their_page()
    {
        _factory.Catalog.Person(500, "Michael Mann", "Directing", (949, true), (1001, true));

        var film = await _client.GetFromJsonAsync<DetailsDto>("/api/films/1001", Ct);

        Assert.Equal(500, Assert.Single(film!.DirectorPeople).Id);
        Assert.Equal(10010, Assert.Single(film.Cast).Id);
    }

    [Fact]
    public async Task Unknown_person_returns_404()
    {
        var response = await _client.GetAsync("/api/people/424242", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Hidden_gems_explore_rarely_watched_genres_and_skip_watched_films()
    {
        Assert.True((await _client.GetFromJsonAsync<GemsDto>("/api/suggestions/gems", Ct))!.ProfileIsEmpty);
        await ImportAsync(LetterboxdZip.Default());

        var gems = await _client.GetFromJsonAsync<GemsDto>("/api/suggestions/gems", Ct);

        Assert.False(gems!.ProfileIsEmpty);
        Assert.InRange(gems.Genres.Count, 1, 3);
        Assert.NotEmpty(gems.Films);
        Assert.DoesNotContain(gems.Films, f => f.TmdbId is 949 or 129 or 841);
    }

    [Fact]
    public async Task New_releases_only_keep_recent_films()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        _factory.Catalog.Released(1005, today.AddDays(-30)).Released(1007, today.AddDays(-400));
        await ImportAsync(LetterboxdZip.Default());

        var films = await _client.GetFromJsonAsync<List<FilmDto>>("/api/suggestions/new", Ct);

        Assert.Equal([1005], films!.Select(f => f.TmdbId));
    }

    [Fact]
    public async Task Cinema_calendar_lists_french_theatrical_releases_of_the_month()
    {
        var month = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(1);
        _factory.Catalog
            .ReleaseOn(1005, ReleaseType.Theatrical, month.AddDays(9))
            .ReleaseOn(1006, ReleaseType.Theatrical, month.AddDays(2))
            .ReleaseOn(1007, ReleaseType.Theatrical, month.AddDays(4), "US") // pas en France
            .ReleaseOn(1001, ReleaseType.Theatrical, month.AddDays(-20)); // le mois d'avant
        await ImportAsync(LetterboxdZip.Default());

        var view = await _client.GetFromJsonAsync<ReleasesDto>($"/api/releases?year={month.Year}&month={month.Month}&kind=cinema", Ct);

        Assert.Equal([1006, 1005], view!.Films.Select(f => f.Film.TmdbId));
        Assert.Equal(month.AddDays(2), view.Films[0].Date);
        Assert.All(view.Films, f => Assert.Equal("FR", f.Country));
    }

    [Fact]
    public async Task Digital_calendar_uses_the_first_digital_release_anywhere()
    {
        var month = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        _factory.Catalog
            .ReleaseOn(1005, ReleaseType.Digital, month.AddDays(5), "CA")
            .ReleaseOn(1005, ReleaseType.Digital, month.AddDays(20), "FR")
            .ReleaseOn(1006, ReleaseType.Digital, month.AddDays(-10), "US") // déjà sorti le mois d'avant
            .ReleaseOn(1006, ReleaseType.Digital, month.AddDays(3), "FR");
        await ImportAsync(LetterboxdZip.Default());

        var view = await _client.GetFromJsonAsync<ReleasesDto>($"/api/releases?year={month.Year}&month={month.Month}&kind=digital", Ct);

        var film = Assert.Single(view!.Films);
        Assert.Equal(1005, film.Film.TmdbId);
        Assert.Equal("CA", film.Country);
        Assert.Equal(month.AddDays(5), film.Date);
    }

    [Theory]
    [InlineData("year=2026&month=13&kind=cinema")]
    [InlineData("year=2026&month=5&kind=torrent")]
    [InlineData("year=1990&month=5&kind=cinema")]
    public async Task Invalid_release_month_or_kind_is_rejected(string query)
    {
        var response = await _client.GetAsync("/api/releases?" + query, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Stats_count_films_hours_and_years()
    {
        await ImportAsync(LetterboxdZip.Default());

        var stats = await _client.GetFromJsonAsync<StatsDto>("/api/stats", Ct);

        Assert.Equal(3, stats!.FilmCount);
        Assert.Equal(360, stats.TotalMinutes);
        Assert.Equal(2, stats.RatedCount);
        Assert.Equal(3, stats.Years.Sum(y => y.Count) + stats.UndatedCount);
        Assert.Equal(2023, Assert.Single(stats.Years).Year);
        Assert.Equal(841, stats.Oldest!.TmdbId);
    }

    [Fact]
    public async Task Together_proposes_films_neither_of_us_has_seen()
    {
        await ImportAsync(LetterboxdZip.Default());

        var friend = await AddFriendAsync("Camille", FriendZip);
        Assert.Equal("Camille", friend.Name);

        var friends = await _client.GetFromJsonAsync<List<FriendDto>>("/api/friends", Ct);
        Assert.Equal(3, Assert.Single(friends!).Matched);

        // Les films de l'ami ne se mélangent pas aux miens.
        Assert.Equal(3, (await _client.GetFromJsonAsync<StatsDto>("/api/stats", Ct))!.FilmCount);

        var together = await _client.GetFromJsonAsync<TogetherDto>($"/api/friends/{friend.Id}/together", Ct);
        Assert.Equal("Camille", together!.FriendName);
        Assert.NotEmpty(together.Films);
        var ids = together.Films.Select(f => f.Film.TmdbId).ToList();
        Assert.DoesNotContain(949, ids);
        Assert.DoesNotContain(1001, ids);
        Assert.DoesNotContain(1005, ids);
        Assert.All(together.Films, f => Assert.InRange(f.Score, 0, 100));
    }

    [Fact]
    public async Task Deleting_a_friend_removes_their_films()
    {
        var friend = await AddFriendAsync("Camille", FriendZip);

        (await _client.DeleteAsync($"/api/friends/{friend.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Empty((await _client.GetFromJsonAsync<List<FriendDto>>("/api/friends", Ct))!);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/friends/{friend.Id}/together", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/friends/{Guid.NewGuid()}", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Un prénom vraiment beaucoup trop long pour être raisonnable, vraiment trop")]
    public async Task Friend_name_is_validated(string name)
    {
        using var content = new ByteArrayContent(FriendZip);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");

        var response = await _client.PostAsync("/api/friends?name=" + Uri.EscapeDataString(name), content, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Friend_upload_must_be_a_zip()
    {
        using var content = new StringContent("pas un zip");

        var response = await _client.PostAsync("/api/friends?name=Camille", content, Ct);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    private async Task<FriendDto> AddFriendAsync(string name, byte[] zip)
    {
        using var content = new ByteArrayContent(zip);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        var response = await _client.PostAsync("/api/friends?name=" + Uri.EscapeDataString(name), content, Ct);
        response.EnsureSuccessStatusCode();
        var friend = (await response.Content.ReadFromJsonAsync<FriendDto>(Ct))!;
        for (var i = 0; i < 100; i++)
        {
            var friends = await _client.GetFromJsonAsync<List<FriendDto>>("/api/friends", Ct);
            if (friends!.Single(f => f.Id == friend.Id).Pending == 0) return friend;
            await Task.Delay(50, Ct);
        }

        throw new TimeoutException();
    }

    private async Task ImportAsync(byte[] zip)
    {
        using var content = new ByteArrayContent(zip);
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

    private sealed record FilmDto(int TmdbId);

    private sealed record SeenDto(int TmdbId, decimal? MyRating);

    private sealed record PersonDto(string Name, string? Department, List<SeenDto> Seen, List<FilmDto> ToDiscover);

    private sealed record RefDto(int Id, string Name);

    private sealed record DetailsDto(List<RefDto> DirectorPeople, List<RefDto> Cast);

    private sealed record GemsDto(bool ProfileIsEmpty, List<string> Genres, List<FilmDto> Films);

    private sealed record YearDto(int Year, int Count);

    private sealed record StatsDto(int FilmCount, int TotalMinutes, int RatedCount, List<YearDto> Years, int UndatedCount, FilmDto? Oldest);

    private sealed record FriendDto(Guid Id, string Name, int Matched, int Pending);

    private sealed record TogetherFilmDto(FilmDto Film, double Score);

    private sealed record ReleaseFilmDto(DateOnly Date, string Country, FilmDto Film);

    private sealed record ReleasesDto(List<ReleaseFilmDto> Films);

    private sealed record TogetherDto(string FriendName, List<TogetherFilmDto> Films);
}
