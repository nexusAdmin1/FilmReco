using FilmReco.Application.Profile;

namespace FilmReco.Api.Endpoints;

internal static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/profile").WithTags("Profile");

        group.MapGet("/", async (GetTasteProfile handler, CancellationToken ct) => TypedResults.Ok(await handler.HandleAsync(ct)))
            .WithName("GetTasteProfile")
            .WithSummary("Profil de goût : genres, réalisateurs, décennies, pays et durées, pondérés par les notes.");

        return app;
    }
}
