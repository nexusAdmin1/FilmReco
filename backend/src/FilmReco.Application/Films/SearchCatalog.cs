using FilmReco.Application.Abstractions;
using FilmReco.Domain.Films;

namespace FilmReco.Application.Films;

/// <summary>Recherche libre dans TMDB, utilisée pour corriger à la main un film non reconnu.</summary>
public sealed class SearchCatalog(IFilmCatalog catalog)
{
    public async Task<IReadOnlyList<FilmCandidate>> HandleAsync(string query, int? year, CancellationToken cancellationToken)
    {
        var results = await catalog.SearchAsync(query.Trim(), year, cancellationToken);
        return [.. results.OrderByDescending(r => r.Popularity).Take(20)];
    }
}
