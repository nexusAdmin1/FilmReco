namespace FilmReco.Domain.Taste;

/// <summary>Une raison pour laquelle un film colle au profil (ex. réalisateur « Michael Mann »).</summary>
public sealed record AffinityReason(TasteDimension Dimension, string Key, double Affinity);

public sealed record AffinityResult(AffinityScore Score, IReadOnlyList<AffinityReason> Reasons);

public sealed record KeyAffinity(string Key, double Affinity);

/// <summary>Contribution d'un axe au score, en points (positifs ou négatifs) autour de 50.</summary>
public sealed record BreakdownItem(TasteDimension Dimension, double Points, double Affinity, IReadOnlyList<KeyAffinity> Keys);

/// <summary>Détail du score ; QualityPoints = part de la note du public TMDB (null si trop peu de votes).</summary>
public sealed record ScoreBreakdown(AffinityScore Score, IReadOnlyList<BreakdownItem> Items, double? QualityPoints);

/// <summary>
/// Le moteur commun aux suggestions, au questionnaire et à la recherche :
/// profil de goût + film candidat → score d'affinité de 0 à 100.
///
/// 1. Pour chaque axe connu du film, on lit l'affinité du profil :
///    genres et pays = moyenne, réalisateurs = le meilleur (un réalisateur adoré suffit),
///    décennie et durée = la valeur unique.
/// 2. Moyenne pondérée de ces axes (les axes inconnus sont ignorés, les poids sont renormalisés).
/// 3. Un peu de « qualité » TMDB (note moyenne du public), pour départager deux films proches du profil.
/// 4. Passage sur 0-100 par une tangente hyperbolique : 50 = neutre, et les écarts restent lisibles.
/// </summary>
public static class AffinityScorer
{
    public static readonly IReadOnlyDictionary<TasteDimension, double> Weights = new Dictionary<TasteDimension, double>
    {
        [TasteDimension.Genre] = 0.35,
        [TasteDimension.Director] = 0.25,
        [TasteDimension.Decade] = 0.15,
        [TasteDimension.Country] = 0.15,
        [TasteDimension.Runtime] = 0.10,
    };

    /// <summary>Part de la note du public TMDB dans le score brut.</summary>
    public const double QualityShare = 0.2;

    /// <summary>En dessous de ce nombre de votes TMDB, la note du public est ignorée.</summary>
    public const int MinVotesForQuality = 50;

    /// <summary>Raideur de la courbe 0-100 : une affinité brute de 0,25 donne environ 88.</summary>
    public const double Steepness = 4;

    public const double MinReasonAffinity = 0.03;

    public static AffinityResult Score(TasteProfile profile, FilmFeatures film)
    {
        var c = Compute(profile, film);

        var topReasons = c.Reasons
            .Where(r => r.Affinity >= MinReasonAffinity)
            .OrderByDescending(r => r.Affinity * Weights[r.Dimension])
            .Take(3)
            .ToList();

        return new AffinityResult(c.Score, topReasons);
    }

    /// <summary>
    /// Détail du score, axe par axe : l'écart à 50 est réparti entre les axes au prorata de leur
    /// contribution (« 87 = 50 + genres 12 + réalisateur 20 + … »). La somme des points vaut exactement score − 50.
    /// </summary>
    public static ScoreBreakdown Explain(TasteProfile profile, FilmFeatures film)
    {
        var c = Compute(profile, film);
        var spread = c.Score.Value - 50;

        double PointsFor(double contribution) => Math.Abs(c.Raw) < 1e-9 ? 0 : spread * contribution / c.Raw;

        var items = c.PerDimension
            .Select(d => new BreakdownItem(
                d.Dimension,
                PointsFor(c.TasteShare * Weights[d.Dimension] / c.TotalWeight * d.Affinity),
                d.Affinity,
                [.. c.Reasons.Where(r => r.Dimension == d.Dimension).Select(r => new KeyAffinity(r.Key, r.Affinity))]))
            .ToList();

        double? qualityPoints = c.Quality is { } q ? PointsFor(QualityShare * q) : null;
        return new ScoreBreakdown(c.Score, items, qualityPoints);
    }

    private sealed record Computation(
        AffinityScore Score,
        double Raw,
        double TasteShare,
        double TotalWeight,
        double? Quality,
        IReadOnlyList<(TasteDimension Dimension, double Affinity)> PerDimension,
        IReadOnlyList<AffinityReason> Reasons);

    private static Computation Compute(TasteProfile profile, FilmFeatures film)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(film);

        var perDimension = new List<(TasteDimension Dimension, double Affinity)>();
        var reasons = new List<AffinityReason>();

        void Mean(TasteDimension dimension, IEnumerable<string> keys)
        {
            var values = keys.Distinct().Select(k => (Key: k, Affinity: profile.AffinityFor(dimension, k))).ToList();
            if (values.Count == 0) return;
            perDimension.Add((dimension, values.Average(v => v.Affinity)));
            reasons.AddRange(values.Select(v => new AffinityReason(dimension, v.Key, v.Affinity)));
        }

        void Best(TasteDimension dimension, IEnumerable<string> keys)
        {
            var values = keys.Distinct().Select(k => (Key: k, Affinity: profile.AffinityFor(dimension, k))).ToList();
            if (values.Count == 0) return;
            var best = values.MaxBy(v => v.Affinity);
            perDimension.Add((dimension, best.Affinity));
            reasons.Add(new AffinityReason(dimension, best.Key, best.Affinity));
        }

        void Single(TasteDimension dimension, string? key)
        {
            if (key is null) return;
            var affinity = profile.AffinityFor(dimension, key);
            perDimension.Add((dimension, affinity));
            reasons.Add(new AffinityReason(dimension, key, affinity));
        }

        Mean(TasteDimension.Genre, film.Genres);
        Best(TasteDimension.Director, film.Directors);
        Single(TasteDimension.Decade, TasteProfile.DecadeOf(film.Year));
        Mean(TasteDimension.Country, film.Countries);
        Single(TasteDimension.Runtime, TasteProfile.RuntimeBucketOf(film.RuntimeMinutes));

        var totalWeight = perDimension.Sum(d => Weights[d.Dimension]);
        var taste = totalWeight > 0 ? perDimension.Sum(d => Weights[d.Dimension] * d.Affinity) / totalWeight : 0;

        double? quality = film.VoteAverage is { } vote && film.VoteCount >= MinVotesForQuality
            ? Math.Clamp((vote - 6.5) / 2, -1, 1)
            : null;
        var tasteShare = quality is null ? 1 : 1 - QualityShare;
        var raw = (tasteShare * taste) + (quality is { } q ? QualityShare * q : 0);

        var score = AffinityScore.From(50 + (50 * Math.Tanh(raw * Steepness)));
        return new Computation(score, raw, tasteShare, totalWeight, quality, perDimension, reasons);
    }
}
