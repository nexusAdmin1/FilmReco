namespace FilmReco.Domain.Taste;

/// <summary>
/// Effet des réponses au questionnaire, appliqué PAR-DESSUS le profil de goût :
/// - des <b>filtres</b> (durée max, époque, genres exclus) qui écartent un film ;
/// - des <b>bonus</b> par genre (ex. « envie de rire » → Comédie +1) et un bonus « découverte »
///   pour les réalisateurs jamais vus.
/// Le score final reste ancré sur l'affinité : le questionnaire oriente, il ne remplace pas le profil.
/// </summary>
public sealed record QuizAdjustment
{
    /// <summary>
    /// Part de l'écart restant comblée par un bonus de genre maximal : +1 rapproche le score de 100
    /// de moitié, -1 le rapproche de 0 de moitié. Le score ne sature jamais, l'ordre d'affinité est conservé.
    /// </summary>
    public const double GenreWeight = 0.5;

    /// <summary>Part de l'écart jusqu'à 100 comblée quand aucun réalisateur du film n'a été vu (mode découverte).</summary>
    public const double NoveltyWeight = 0.25;

    public static readonly QuizAdjustment None = new();

    /// <summary>Bonus par genre, entre -1 et +1.</summary>
    public IReadOnlyDictionary<string, double> GenreBonus { get; init; } = new Dictionary<string, double>();

    public IReadOnlySet<string> ExcludedGenres { get; init; } = new HashSet<string>();

    public int? MaxRuntime { get; init; }
    public int? FromYear { get; init; }
    public int? ToYear { get; init; }

    /// <summary>Favorise les réalisateurs jamais vus.</summary>
    public bool PreferNovelty { get; init; }

    /// <summary>
    /// Le film passe-t-il les filtres ? Une information inconnue (durée absente d'une liste TMDB…)
    /// ne fait pas échouer le filtre : il sera revérifié avec la fiche complète.
    /// </summary>
    public bool Accepts(FilmFeatures film)
    {
        ArgumentNullException.ThrowIfNull(film);
        if (film.Genres.Any(ExcludedGenres.Contains)) return false;
        if (MaxRuntime is { } max && film.RuntimeMinutes is { } runtime && runtime > max) return false;
        if (FromYear is { } from && film.Year is { } y1 && y1 < from) return false;
        if (ToYear is { } to && film.Year is { } y2 && y2 > to) return false;
        return true;
    }

    /// <summary>Combine deux ajustements (bonus additionnés et bornés, filtres les plus stricts).</summary>
    public QuizAdjustment Merge(QuizAdjustment other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var bonus = GenreBonus.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
        foreach (var (genre, value) in other.GenreBonus)
        {
            bonus[genre] = Math.Clamp(bonus.GetValueOrDefault(genre) + value, -1, 1);
        }

        return new QuizAdjustment
        {
            GenreBonus = bonus,
            ExcludedGenres = ExcludedGenres.Union(other.ExcludedGenres).ToHashSet(),
            MaxRuntime = Min(MaxRuntime, other.MaxRuntime),
            FromYear = Max(FromYear, other.FromYear),
            ToYear = Min(ToYear, other.ToYear),
            PreferNovelty = PreferNovelty || other.PreferNovelty,
        };
    }

    private static int? Min(int? a, int? b) => a is null ? b : b is null ? a : Math.Min(a.Value, b.Value);

    private static int? Max(int? a, int? b) => a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);
}

/// <summary>Score du questionnaire : affinité avec le profil + bonus des réponses.</summary>
public static class QuizScorer
{
    public static AffinityResult Score(TasteProfile profile, FilmFeatures film, QuizAdjustment adjustment)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(film);
        ArgumentNullException.ThrowIfNull(adjustment);

        var affinity = AffinityScorer.Score(profile, film);
        var lift = 0.0;
        var drop = 0.0;
        var reasons = new List<AffinityReason>();

        var matched = film.Genres.Where(adjustment.GenreBonus.ContainsKey).ToList();
        if (matched.Count > 0)
        {
            // Le meilleur genre compte pleinement, un genre malvenu tire vers le bas.
            var best = matched.Max(g => adjustment.GenreBonus[g]);
            var worst = matched.Min(g => adjustment.GenreBonus[g]);
            lift += QuizAdjustment.GenreWeight * Math.Max(best, 0);
            drop += QuizAdjustment.GenreWeight * Math.Max(-worst, 0);
            reasons.AddRange(matched
                .Where(g => adjustment.GenreBonus[g] > 0)
                .OrderByDescending(g => adjustment.GenreBonus[g])
                .Take(2)
                .Select(g => new AffinityReason(TasteDimension.Genre, g, adjustment.GenreBonus[g])));
        }

        if (adjustment.PreferNovelty && film.Directors.Count > 0
            && film.Directors.All(d => !profile.WeightsFor(TasteDimension.Director).Any(w => w.Key == d)))
        {
            lift += QuizAdjustment.NoveltyWeight;
        }

        var value = affinity.Score.Value;
        var score = AffinityScore.From(value + (100 - value) * lift - value * drop);
        var allReasons = reasons
            .Concat(affinity.Reasons.Where(r => !reasons.Any(x => x.Dimension == r.Dimension && x.Key == r.Key)))
            .Take(3)
            .ToList();

        return new AffinityResult(score, allReasons);
    }
}
