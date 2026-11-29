using FilmReco.Application.Quiz;

namespace FilmReco.Api.Endpoints;

/// <summary>Questionnaire « Qu'est-ce qu'on regarde ce soir ? ».</summary>
internal static class QuizEndpoints
{
    public static IEndpointRouteBuilder MapQuizEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quiz").WithTags("Quiz");

        group.MapGet("/", () => TypedResults.Ok(GetQuizResults.Questions))
            .WithName("GetQuizQuestions")
            .WithSummary("Les questions et leurs options.");

        group.MapPost("/results", async (QuizAnswers answers, GetQuizResults handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(answers, ct)))
            .WithName("GetQuizResults")
            .WithSummary("Films non vus adaptés aux réponses, classés par affinité + bonus du questionnaire.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return group;
    }
}
