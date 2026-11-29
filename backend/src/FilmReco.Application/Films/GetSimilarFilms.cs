using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Domain.Films;

namespace FilmReco.Application.Films;

/// <summary>« Plus comme celui-ci » : les recommandations TMDB d'un film, classées selon mon profil.</summary>
public sealed class GetSimilarFilms(
    IFilmCatalog catalog,
    FilmCache filmCache,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int MinCandidates = 10;

    public async Task<IReadOnlyList<RankedFilm>> HandleAsync(int tmdbId, bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        if (tmdbId <= 0) throw new InvalidInputException("Identifiant de film invalide.");
        var id = new TmdbId(tmdbId);
        var film = await filmCache.GetOrFetchAsync(id, cancellationToken) ?? throw new NotFoundException("Film introuvable.");

        var candidates = (await Tmdb.OrEmptyAsync(() => catalog.GetRecommendationsAsync(id, cancellationToken))).ToList();

        // Peu de recommandations (film rare) : on complète avec les mieux notés de son genre principal.
        if (candidates.Count < MinCandidates && film.Genres.Count > 0)
        {
            var genres = await Tmdb.OrEmptyAsync(() => catalog.GetGenresAsync(cancellationToken));
            if (genres.FirstOrDefault(g => string.Equals(g.Name, film.Genres[0], StringComparison.OrdinalIgnoreCase)) is { } genre)
            {
                candidates.AddRange(await Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(
                    new DiscoverQuery(GenreId: genre.Id, MinVoteCount: 300, Sort: DiscoverSort.Rating), 1, cancellationToken)));
            }
        }

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var similarTo = candidates.Select(c => c.Id).Distinct().ToDictionary(c => c, _ => (IReadOnlyList<string>)[film.Title]);

        return await ranker.RankAsync(
            profile,
            candidates.Where(c => c.Id != id),
            snapshot,
            new RankingOptions(
                Limit: 12,
                DetailsBudget: 30,
                SimilarTo: similarTo,
                ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);
    }
}
