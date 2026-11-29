using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Suggestions;

/// <param name="SimilarTo">Pour chaque candidat, les films vus qui l'ont fait remonter.</param>
public sealed record CandidatePool(IReadOnlyList<CatalogFilm> Films, IReadOnlyDictionary<TmdbId, IReadOnlyList<string>> SimilarTo);

/// <summary>
/// Films candidats pour un profil, à partir de deux sources TMDB :
/// - les recommandations des films les mieux notés (« parce que vous avez aimé… ») ;
/// - les films les mieux notés des genres préférés.
/// </summary>
public sealed class TasteCandidates(IFilmCatalog catalog)
{
    public async Task<CandidatePool> ForAsync(
        TasteProfile profile,
        IReadOnlyList<WatchedFilmEntry> watched,
        int seedCount,
        int genreCount,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(watched);

        // Graines : films vus qui ont le plus plu (meilleure note, puis les plus récents).
        var seeds = watched
            .Where(w => TasteProfile.Signal(w.Rating, profile.ReferenceRating) > 0)
            .OrderByDescending(w => w.Rating ?? 0)
            .ThenByDescending(w => w.LastWatchedOn)
            .Take(seedCount)
            .Select(w => w.Film)
            .ToList();

        var recommendationTasks = seeds.Select(async seed =>
            (Seed: seed, Films: await Tmdb.OrEmptyAsync(() => catalog.GetRecommendationsAsync(seed.Id, cancellationToken))));

        var genres = await Tmdb.OrEmptyAsync(() => catalog.GetGenresAsync(cancellationToken));
        var favoriteGenreIds = profile.WeightsFor(TasteDimension.Genre)
            .Where(w => w.FilmCount >= 3 && w.Affinity > 0)
            .OrderByDescending(w => w.Affinity)
            .Take(genreCount)
            .Select(w => genres.FirstOrDefault(g => string.Equals(g.Name, w.Key, StringComparison.OrdinalIgnoreCase))?.Id)
            .OfType<int>()
            .ToList();

        var discoverTasks = favoriteGenreIds.Select(id => Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(
            new DiscoverQuery(GenreId: id, MinVoteCount: 300, Sort: DiscoverSort.Rating), 1, cancellationToken)));

        var recommendations = await Task.WhenAll(recommendationTasks);
        var discovered = await Task.WhenAll(discoverTasks);

        var similarTo = new Dictionary<TmdbId, List<string>>();
        foreach (var (seed, films) in recommendations)
        {
            foreach (var film in films)
            {
                if (!similarTo.TryGetValue(film.Id, out var titles))
                {
                    similarTo[film.Id] = titles = [];
                }

                if (titles.Count < 2)
                {
                    titles.Add(seed.Title);
                }
            }
        }

        return new CandidatePool(
            [.. recommendations.SelectMany(r => r.Films).Concat(discovered.SelectMany(d => d))],
            similarTo.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value));
    }
}
