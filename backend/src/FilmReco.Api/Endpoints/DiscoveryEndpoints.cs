using FilmReco.Application.Abstractions;
using FilmReco.Application.Ranking;
using FilmReco.Application.Search;
using FilmReco.Application.Suggestions;

namespace FilmReco.Api.Endpoints;

/// <summary>Recherche par critères, suggestions et données de référence (genres).</summary>
internal static class DiscoveryEndpoints
{
    public static IEndpointRouteBuilder MapDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/films/genres", async (IFilmCatalog catalog, CancellationToken ct) =>
                TypedResults.Ok((await catalog.GetGenresAsync(ct)).OrderBy(g => g.Name, StringComparer.CurrentCulture).ToList()))
            .WithTags("Films")
            .WithName("GetGenres")
            .WithSummary("Genres TMDB (identifiant + nom), pour les filtres.");

        app.MapGet("/api/search", async (
                int? genreId, int? decade, string? country, int? minRuntime, int? maxRuntime, bool? onlyMyPlatforms,
                SearchFilms handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(new SearchCriteria(genreId, decade, country, minRuntime, maxRuntime, onlyMyPlatforms ?? false), ct)))
            .WithTags("Search")
            .WithName("SearchByCriteria")
            .WithSummary("Films non vus correspondant aux critères, triés par affinité.")
            .Produces<IReadOnlyList<RankedFilm>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        app.MapGet("/api/suggestions", async (bool? onlyMyPlatforms, GetSuggestions handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(onlyMyPlatforms ?? false, ct)))
            .WithTags("Suggestions")
            .WithName("GetSuggestions")
            .WithSummary("Films non vus, classés par affinité avec le profil.");

        return app;
    }
}
