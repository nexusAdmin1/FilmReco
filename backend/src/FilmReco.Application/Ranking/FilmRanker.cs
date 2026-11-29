using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Films;
using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Ranking;

/// <summary>
/// Classe des films candidats par affinité, en deux passes pour limiter les appels TMDB :
/// 1. pré-score sur ce que donne la liste TMDB (genres, année, note du public) ;
/// 2. fiche complète (réalisateurs, pays, durée — mise en cache) pour les meilleurs, puis score final.
/// En option, ne garde que les films disponibles sur les plateformes de l'utilisateur.
/// </summary>
public sealed class FilmRanker(FilmCache filmCache, IFilmCatalog catalog)
{
    private const int MaxParallelCalls = 6;

    public async Task<IReadOnlyList<RankedFilm>> RankAsync(
        TasteProfile profile,
        IEnumerable<CatalogFilm> candidates,
        UserLibrarySnapshot library,
        RankingOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(options);

        var adjustment = options.Adjustment;
        AffinityResult Score(FilmFeatures f) =>
            adjustment is null ? AffinityScorer.Score(profile, f) : QuizScorer.Score(profile, f, adjustment);

        var unique = candidates
            .Where(c => !library.Watched.Contains(c.Id) && !library.Hidden.Contains(c.Id))
            .Where(c => !options.ExcludeWatchlist || !library.Watchlist.Contains(c.Id))
            .Where(c => adjustment?.Accepts(PartialFeatures(c)) ?? true)
            .GroupBy(c => c.Id)
            .Select(g => g.First())
            .ToList();

        var shortlist = unique
            .Select(c => (Candidate: c, Score: Score(PartialFeatures(c)).Score))
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Candidate.Popularity)
            .Take(options.DetailsBudget)
            .Select(x => x.Candidate)
            .ToList();

        var films = await filmCache.GetOrFetchManyAsync([.. shortlist.Select(c => c.Id)], cancellationToken);

        var ranked = shortlist
            .Where(c => films.ContainsKey(c.Id))
            .Select(c => (Candidate: c, Film: films[c.Id], Features: FilmFeatures.From(films[c.Id], c.VoteAverage, c.VoteCount)))
            .Where(x => adjustment?.Accepts(x.Features) ?? true)
            .Select(x => (x.Candidate, x.Film, Result: Score(x.Features)))
            .OrderByDescending(x => x.Result.Score)
            .ThenByDescending(x => x.Candidate.Popularity)
            .ToList();

        if (options.ProviderIds is { Count: > 0 } providers)
        {
            var available = await AvailableOnAsync([.. ranked.Select(x => x.Film.Id)], providers, cancellationToken);
            ranked = [.. ranked.Where(x => available.Contains(x.Film.Id))];
        }

        return ranked
            .Take(options.Limit)
            .Select(x => new RankedFilm(
                x.Film.Id.Value,
                x.Film.Title,
                x.Film.OriginalTitle,
                x.Film.Year,
                x.Film.RuntimeMinutes,
                x.Film.PosterPath ?? x.Candidate.PosterPath,
                x.Film.Overview,
                x.Film.Genres,
                x.Film.Directors,
                x.Film.Countries,
                Math.Round(x.Result.Score.Value, 1),
                [.. x.Result.Reasons.Select(r => new RankingReason(r.Dimension.ToString().ToLowerInvariant(), r.Key))],
                library.Watchlist.Contains(x.Film.Id),
                options.SimilarTo?.GetValueOrDefault(x.Film.Id) ?? [],
                library.Marks.TryGetValue(x.Film.Id, out var mark) ? MarkNames.Of(mark) : null))
            .ToList();
    }

    /// <summary>Films inclus dans l'abonnement d'au moins une des plateformes (offres mises en cache par le catalogue).</summary>
    private async Task<HashSet<TmdbId>> AvailableOnAsync(IReadOnlyList<TmdbId> ids, IReadOnlySet<int> providers, CancellationToken cancellationToken)
    {
        var available = new System.Collections.Concurrent.ConcurrentBag<TmdbId>();
        await Parallel.ForEachAsync(
            ids,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelCalls, CancellationToken = cancellationToken },
            async (id, ct) =>
            {
                var offers = await Tmdb.OrDefaultAsync(() => catalog.GetWatchProvidersAsync(id, ct), WatchAvailability.None);
                if (offers.Subscription.Any(p => providers.Contains(p.Id)))
                {
                    available.Add(id);
                }
            });
        return [.. available];
    }

    private static FilmFeatures PartialFeatures(CatalogFilm c) =>
        new(c.Genres, [], [], c.Year, null, c.VoteAverage, c.VoteCount);
}

/// <param name="Limit">Nombre de films renvoyés.</param>
/// <param name="DetailsBudget">Nombre maximal de fiches complètes chargées (appels TMDB si absentes du cache).</param>
/// <param name="SimilarTo">Pour chaque candidat, les films vus qui l'ont fait remonter (« parce que vous avez aimé… »).</param>
/// <param name="Adjustment">Réponses au questionnaire (filtres + bonus), le cas échéant.</param>
/// <param name="ExcludeWatchlist">Écarter les films déjà dans la watchlist (suggestions, questionnaire).</param>
/// <param name="ProviderIds">Ne garder que les films disponibles en abonnement sur ces plateformes.</param>
public sealed record RankingOptions(
    int Limit,
    int DetailsBudget,
    IReadOnlyDictionary<TmdbId, IReadOnlyList<string>>? SimilarTo = null,
    QuizAdjustment? Adjustment = null,
    bool ExcludeWatchlist = false,
    IReadOnlySet<int>? ProviderIds = null);
