using FilmReco.Application.Import;
using FilmReco.Infrastructure.Letterboxd;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace FilmReco.Api.Endpoints;

internal static class ImportEndpoints
{
    public const string RateLimitPolicy = "import";

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/import").WithTags("Import");

        group.MapPost("/", ImportAsync)
            .WithName("ImportLetterboxdExport")
            .WithSummary("Importe l'export ZIP de Letterboxd (corps de la requête = le fichier ZIP).")
            .Accepts<IFormFile>("application/zip")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicy);

        group.MapGet("/status", async (GetImportStatus handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(ct)))
            .WithName("GetImportStatus")
            .WithSummary("Progression du rapprochement TMDB.");

        return app;
    }

    private static async Task<Results<Ok<ImportSummary>, ProblemHttpResult>> ImportAsync(
        HttpRequest request,
        ImportLetterboxdExport handler,
        IOptions<LetterboxdImportOptions> options,
        CancellationToken ct)
    {
        var (archive, problem) = await ZipUpload.ReadAsync(request, options.Value.MaxArchiveBytes, ct);
        if (problem is not null)
        {
            return problem;
        }

        using (archive)
        {
            return TypedResults.Ok(await handler.HandleAsync(archive!, ct));
        }
    }
}
