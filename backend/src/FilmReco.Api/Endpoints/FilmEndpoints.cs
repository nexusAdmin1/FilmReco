using FilmReco.Application.Films;
using FilmReco.Application.Library;
using FilmReco.Application.Ranking;
using FilmReco.Domain.Films;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FilmReco.Api.Endpoints;

internal static class FilmEndpoints
{
    public static IEndpointRouteBuilder MapFilmEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/films").WithTags("Films");

        group.MapGet("/search", SearchAsync)
            .WithName("SearchFilms")
            .WithSummary("Recherche un film dans TMDB (pour corriger un film non reconnu).");

        group.MapGet("/{tmdbId:int}", async (int tmdbId, GetFilmDetails handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(tmdbId, ct)))
            .WithName("GetFilmDetails")
            .WithSummary("Fiche détaillée : casting, bande-annonce, où le voir, détail du score.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{tmdbId:int}/similar", async (int tmdbId, bool? onlyMyPlatforms, GetSimilarFilms handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(tmdbId, onlyMyPlatforms ?? false, ct)))
            .WithName("GetSimilarFilms")
            .WithSummary("« Plus comme celui-ci » : films proches, classés par affinité.")
            .Produces<IReadOnlyList<RankedFilm>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{tmdbId:int}/mark", async (int tmdbId, SetMarkRequest request, FilmMarks handler, CancellationToken ct) =>
            {
                await handler.SetAsync(tmdbId, request, ct);
                return TypedResults.NoContent();
            })
            .WithName("SetFilmMark")
            .WithSummary("Marque un film : toWatch (à voir), notInterested (pas pour moi), seen (déjà vu, note facultative).")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{tmdbId:int}/mark", async (int tmdbId, FilmMarks handler, CancellationToken ct) =>
            {
                await handler.RemoveAsync(tmdbId, ct);
                return TypedResults.NoContent();
            })
            .WithName("RemoveFilmMark")
            .WithSummary("Retire la marque posée sur un film.");

        return app;
    }

    private static async Task<Results<Ok<List<FilmSearchResult>>, ValidationProblem>> SearchAsync(
        string query, int? year, SearchCatalog handler, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(query) || query.Length > 200)
        {
            errors["query"] = ["La recherche doit contenir entre 1 et 200 caractères."];
        }

        if (year is < 1870 or > 2100)
        {
            errors["year"] = ["Année invalide."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var results = await handler.HandleAsync(query, year, ct);
        return TypedResults.Ok(results.Select(FilmSearchResult.From).ToList());
    }
}

internal sealed record FilmSearchResult(int TmdbId, string Title, string OriginalTitle, int? Year, string? PosterPath)
{
    public static FilmSearchResult From(FilmCandidate c) => new(c.Id.Value, c.Title, c.OriginalTitle, c.Year, c.PosterPath);
}
