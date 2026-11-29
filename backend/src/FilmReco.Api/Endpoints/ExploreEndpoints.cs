using FilmReco.Application.Friends;
using FilmReco.Application.People;
using FilmReco.Application.Ranking;
using FilmReco.Application.Releases;
using FilmReco.Application.Stats;
using FilmReco.Application.Suggestions;
using FilmReco.Infrastructure.Letterboxd;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace FilmReco.Api.Endpoints;

/// <summary>Pages réalisateur/acteur, pépites, nouveautés, calendrier des sorties, statistiques et soirée à deux.</summary>
internal static class ExploreEndpoints
{
    public static IEndpointRouteBuilder MapExploreEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/people/{id:int}", async (int id, GetPerson handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(id, ct)))
            .WithTags("People")
            .WithName("GetPerson")
            .WithSummary("Fiche d'un réalisateur ou d'un acteur : ce que j'ai vu de lui et ce qu'il me reste à découvrir.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/suggestions/gems", async (bool? onlyMyPlatforms, GetExplorations handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HiddenGemsAsync(onlyMyPlatforms ?? false, ct)))
            .WithTags("Suggestions")
            .WithName("GetHiddenGems")
            .WithSummary("Films très bien notés dans des genres et pays que je regarde peu.");

        app.MapGet("/api/suggestions/new", async (bool? onlyMyPlatforms, GetExplorations handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.NewReleasesAsync(onlyMyPlatforms ?? false, ct)))
            .WithTags("Suggestions")
            .WithName("GetNewReleases")
            .WithSummary("Sorties de ces derniers mois, classées par affinité.")
            .Produces<IReadOnlyList<RankedFilm>>();

        app.MapGet("/api/releases", async (int year, int month, string kind, bool? onlyMyPlatforms, GetReleases handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(year, month, kind, onlyMyPlatforms ?? false, ct)))
            .WithTags("Releases")
            .WithName("GetReleases")
            .WithSummary("Calendrier des sorties du mois en France : en salles (kind=cinema) ou en numérique (kind=digital).")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        app.MapGet("/api/stats", async (GetStats handler, CancellationToken ct) => TypedResults.Ok(await handler.HandleAsync(ct)))
            .WithTags("Profile")
            .WithName("GetStats")
            .WithSummary("Statistiques de visionnage : films par année, heures, réalisateurs les plus vus…");

        var friends = app.MapGroup("/api/friends").WithTags("Friends");

        friends.MapGet("/", async (FriendList handler, CancellationToken ct) => TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("GetFriends")
            .WithSummary("Amis dont j'ai importé l'export Letterboxd.");

        friends.MapPost("/", AddFriendAsync)
            .WithName("AddFriend")
            .WithSummary("Ajoute un ami à partir de son export ZIP Letterboxd (corps de la requête = le fichier ZIP).")
            .Accepts<IFormFile>("application/zip")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(ImportEndpoints.RateLimitPolicy);

        friends.MapDelete("/{id:guid}", async (Guid id, FriendList handler, CancellationToken ct) =>
            {
                await handler.DeleteAsync(id, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteFriend")
            .WithSummary("Supprime un ami et ses films importés.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        friends.MapGet("/{id:guid}/together", async (Guid id, bool? onlyMyPlatforms, GetTogether handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(id, onlyMyPlatforms ?? false, ct)))
            .WithName("GetTogether")
            .WithSummary("Films qu'aucun des deux n'a vus et qui devraient plaire aux deux.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Ok<FriendView>, ProblemHttpResult>> AddFriendAsync(
        string name,
        HttpRequest request,
        FriendList handler,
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
            return TypedResults.Ok(await handler.AddAsync(name, archive!, ct));
        }
    }
}
