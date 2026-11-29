using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Application.Watchlist;

namespace FilmReco.Api.Endpoints;

/// <summary>Ma watchlist et mes réglages (plateformes de streaming).</summary>
internal static class MyListEndpoints
{
    public static IEndpointRouteBuilder MapMyListEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/watchlist", async (bool? onlyMyPlatforms, GetWatchlist handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(onlyMyPlatforms ?? false, ct)))
            .WithTags("Watchlist")
            .WithName("GetWatchlist")
            .WithSummary("Watchlist Letterboxd + films « À voir », non vus, triés par affinité.")
            .Produces<IReadOnlyList<RankedFilm>>();

        var settings = app.MapGroup("/api/settings").WithTags("Settings");

        settings.MapGet("/platforms", async (PlatformSettings handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.GetAsync(ct)))
            .WithName("GetPlatforms")
            .WithSummary("Plateformes de streaming disponibles en France et celles que j'ai choisies.");

        settings.MapPut("/platforms", async (PlatformsRequest request, PlatformSettings handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.SetAsync(request.ProviderIds, ct)))
            .WithName("SetPlatforms")
            .WithSummary("Enregistre mes plateformes de streaming.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}

internal sealed record PlatformsRequest(IReadOnlyList<int> ProviderIds);
