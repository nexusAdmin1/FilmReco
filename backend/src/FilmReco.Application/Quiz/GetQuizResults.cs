using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Domain.Films;
using FilmReco.Domain.Taste;

namespace FilmReco.Application.Quiz;

/// <summary>Réponses : identifiant de question → identifiant d'option.</summary>
/// <param name="OnlyMyPlatforms">Ne garder que les films disponibles sur mes plateformes.</param>
public sealed record QuizAnswers(IReadOnlyDictionary<string, string> Answers, bool OnlyMyPlatforms = false);

public sealed record QuizResultView(bool ProfileIsEmpty, IReadOnlyList<RankedFilm> Films);

/// <summary>
/// Questionnaire : les réponses deviennent des filtres et des bonus (<see cref="QuizAdjustment"/>)
/// appliqués par-dessus l'affinité avec le profil.
/// </summary>
public sealed class GetQuizResults(
    IFilmCatalog catalog,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser)
{
    private const int GenresToExplore = 3;
    private const int SeedCount = 5;
    private const int PagesPerGenre = 2;

    public static IReadOnlyList<QuizQuestion> Questions => QuizCatalog.Questions;

    public async Task<QuizResultView> HandleAsync(QuizAnswers answers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(answers);
        var effects = Validate(answers);

        var genres = await catalog.GetGenresAsync(cancellationToken);
        string? NameOf(int id) => genres.FirstOrDefault(g => g.Id == id)?.Name;

        var adjustment = effects
            .Select(e => new QuizAdjustment
            {
                GenreBonus = e.GenreBonus
                    .Select(kv => (Name: NameOf(kv.Key), kv.Value))
                    .Where(x => x.Name is not null)
                    .ToDictionary(x => x.Name!, x => x.Value, StringComparer.Ordinal),
                ExcludedGenres = e.ExcludedGenres.Select(NameOf).OfType<string>().ToHashSet(StringComparer.Ordinal),
                MaxRuntime = e.MaxRuntime,
                FromYear = e.FromYear,
                ToYear = e.ToYear,
                PreferNovelty = e.PreferNovelty,
            })
            .Aggregate(QuizAdjustment.None, (acc, a) => acc.Merge(a));

        var (profile, watched) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);

        // Candidats : les genres demandés (dans l'époque et la durée choisies)…
        var sort = adjustment.PreferNovelty ? DiscoverSort.Rating : DiscoverSort.Popularity;
        var wantedGenres = effects
            .SelectMany(e => e.GenreBonus)
            .GroupBy(kv => kv.Key)
            .Select(g => (Id: g.Key, Bonus: g.Sum(kv => kv.Value)))
            .Where(x => x.Bonus > 0 && NameOf(x.Id) is not null)
            .OrderByDescending(x => x.Bonus)
            .Take(GenresToExplore)
            .Select(x => (int?)x.Id)
            .Append(null); // … plus une recherche sans genre, pour ne pas finir les mains vides.

        var discoverTasks = wantedGenres.SelectMany(genreId => Enumerable.Range(1, PagesPerGenre).Select(page => Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(
            new DiscoverQuery(
                GenreId: genreId,
                FromYear: adjustment.FromYear,
                ToYear: adjustment.ToYear,
                MaxRuntime: adjustment.MaxRuntime,
                MinVoteCount: 200,
                Sort: sort),
            page,
            cancellationToken))));

        // … et, pour une valeur sûre, les recommandations de mes films préférés.
        var seeds = effects.Any(e => e.FromFavorites)
            ? watched
                .Where(w => TasteProfile.Signal(w.Rating, profile.ReferenceRating) > 0)
                .OrderByDescending(w => w.Rating ?? 0)
                .ThenByDescending(w => w.LastWatchedOn)
                .Take(SeedCount)
                .Select(w => w.Film)
                .ToList()
            : [];
        var recommendationTasks = seeds.Select(async seed =>
            (Seed: seed, Films: await Tmdb.OrEmptyAsync(() => catalog.GetRecommendationsAsync(seed.Id, cancellationToken))));

        var discovered = await Task.WhenAll(discoverTasks);
        var recommendations = await Task.WhenAll(recommendationTasks);

        var similarTo = recommendations
            .SelectMany(r => r.Films.Select(f => (f.Id, r.Seed.Title)))
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(x => x.Title).Distinct().Take(2)]);

        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var ranked = await ranker.RankAsync(
            profile,
            discovered.SelectMany(d => d).Concat(recommendations.SelectMany(r => r.Films)),
            snapshot,
            new RankingOptions(
                Limit: 12,
                DetailsBudget: 40,
                SimilarTo: similarTo,
                Adjustment: adjustment,
                ExcludeWatchlist: true,
                ProviderIds: await platforms.FilterAsync(answers.OnlyMyPlatforms, cancellationToken)),
            cancellationToken);

        return new QuizResultView(profile.IsEmpty, ranked);
    }

    private static List<QuizEffect> Validate(QuizAnswers answers)
    {
        if (answers.Answers is null)
            throw new InvalidInputException("Réponses manquantes.");

        var unknown = answers.Answers.Keys.Except(QuizCatalog.Questions.Select(q => q.Id), StringComparer.Ordinal).ToList();
        if (unknown.Count > 0)
            throw new InvalidInputException("Question inconnue.");

        var effects = new List<QuizEffect>();
        foreach (var question in QuizCatalog.Questions)
        {
            if (!answers.Answers.TryGetValue(question.Id, out var option))
                throw new InvalidInputException($"Réponse manquante : « {question.Title} »");

            effects.Add(QuizCatalog.EffectOf(question.Id, option ?? string.Empty)
                ?? throw new InvalidInputException($"Réponse invalide : « {question.Title} »"));
        }

        return effects;
    }
}
