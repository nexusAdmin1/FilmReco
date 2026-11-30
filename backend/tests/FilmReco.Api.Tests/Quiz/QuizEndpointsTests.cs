using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmReco.Api.Tests.Import;

namespace FilmReco.Api.Tests.Quiz;

public class QuizEndpointsTests : IDisposable
{
    private readonly FilmRecoApiFactory _factory = new();
    private readonly HttpClient _client;

    public QuizEndpointsTests() => _client = _factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Questions_are_listed_with_their_options()
    {
        var questions = await _client.GetFromJsonAsync<List<QuestionDto>>("/api/quiz", Ct);

        Assert.Equal(["mood", "animation", "time", "era", "familiarity", "company"], questions!.Select(q => q.Id));
        Assert.All(questions!, q => Assert.True(q.Options.Count >= 2));
    }

    [Fact]
    public async Task Family_evening_excludes_horror_and_respects_runtime_and_era()
    {
        var result = await PostAsync(Answers("rire", "court", "recent", "decouverte", "famille"));

        Assert.NotEmpty(result.Films);
        Assert.Equal(1006, result.Films[0].TmdbId);
        Assert.DoesNotContain(result.Films, f => f.Genres.Contains("Horror"));
        Assert.All(result.Films, f => Assert.True(f.RuntimeMinutes <= 100));
        Assert.All(result.Films, f => Assert.True(f.Year >= 2010));
    }

    [Fact]
    public async Task Answers_steer_the_ranking_and_watched_films_are_excluded()
    {
        await ImportAsync();

        var result = await PostAsync(Answers("frissons", "libre", "peu-importe", "valeur-sure", "seul"));

        Assert.False(result.ProfileIsEmpty);
        Assert.DoesNotContain(result.Films, f => f.TmdbId is 949 or 129 or 841);
        Assert.Equal(1001, result.Films[0].TmdbId);
        Assert.Contains("Heat", result.Films[0].SimilarTo);
        Assert.Equal(result.Films.OrderByDescending(f => f.Score).Select(f => f.Score), result.Films.Select(f => f.Score));

        var laugh = await PostAsync(Answers("rire", "libre", "peu-importe", "decouverte", "seul"));
        Assert.Contains(laugh.Films[0].Genres, g => g == "Comedy" || g == "Animation");
    }

    [Fact]
    public async Task No_animation_excludes_animated_films()
    {
        var withAnimation = await PostAsync(Answers("rire", "libre", "peu-importe", "decouverte", "famille", animation: "oui"));
        Assert.Contains(withAnimation.Films, f => f.Genres.Contains("Animation"));

        var result = await PostAsync(Answers("rire", "libre", "peu-importe", "decouverte", "famille", animation: "non"));

        Assert.NotEmpty(result.Films);
        Assert.DoesNotContain(result.Films, f => f.Genres.Contains("Animation"));
    }

    [Theory]
    [InlineData("mood", "danser")]
    [InlineData("animation", "parfois")]
    [InlineData("pizza", "oui")]
    public async Task Unknown_question_or_option_is_rejected(string question, string option)
    {
        var answers = Answers("rire", "court", "recent", "decouverte", "seul");
        answers[question] = option;

        var response = await _client.PostAsJsonAsync("/api/quiz/results", new { answers }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Missing_answer_is_rejected()
    {
        var answers = Answers("rire", "court", "recent", "decouverte", "seul");
        answers.Remove("era");

        var response = await _client.PostAsJsonAsync("/api/quiz/results", new { answers }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Dictionary<string, string> Answers(
        string mood, string time, string era, string familiarity, string company, string animation = "peu-importe") =>
        new()
        {
            ["mood"] = mood, ["animation"] = animation, ["time"] = time, ["era"] = era,
            ["familiarity"] = familiarity, ["company"] = company,
        };

    private async Task<ResultDto> PostAsync(Dictionary<string, string> answers)
    {
        var response = await _client.PostAsJsonAsync("/api/quiz/results", new { answers }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ResultDto>(Ct))!;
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

    private sealed record QuestionDto(string Id, string Title, List<OptionDto> Options);

    private sealed record OptionDto(string Id, string Label, string Hint);

    private sealed record ResultDto(bool ProfileIsEmpty, List<FilmDto> Films);

    private sealed record FilmDto(int TmdbId, string Title, int? Year, int? RuntimeMinutes, double Score, List<string> Genres, List<string> SimilarTo);
}
