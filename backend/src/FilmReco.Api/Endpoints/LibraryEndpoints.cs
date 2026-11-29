using FilmReco.Application.Library;

namespace FilmReco.Api.Endpoints;

internal static class LibraryEndpoints
{
    public static IEndpointRouteBuilder MapLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/library").WithTags("Library");

        group.MapGet("/unmatched", async (UnmatchedEntries handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("GetUnmatchedEntries")
            .WithSummary("Films de l'export que TMDB n'a pas reconnus avec certitude.");

        group.MapPut("/{entryId:guid}/match", async (Guid entryId, ManualMatchRequest body, UnmatchedEntries handler, CancellationToken ct) =>
            {
                await handler.MatchAsync(entryId, body.TmdbId, ct);
                return TypedResults.NoContent();
            })
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("MatchEntryManually")
            .WithSummary("Associe à la main un film de la bibliothèque à un film TMDB.");

        group.MapPost("/{entryId:guid}/ignore", async (Guid entryId, UnmatchedEntries handler, CancellationToken ct) =>
            {
                await handler.IgnoreAsync(entryId, ct);
                return TypedResults.NoContent();
            })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("IgnoreEntry")
            .WithSummary("Écarte un film non reconnu (il ne comptera pas dans le profil).");

        return app;
    }
}

internal sealed record ManualMatchRequest(int TmdbId);
