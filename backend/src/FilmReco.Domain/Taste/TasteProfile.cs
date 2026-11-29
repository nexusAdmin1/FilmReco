using System.Globalization;
using FilmReco.Domain.Films;

namespace FilmReco.Domain.Taste;

/// <summary>
/// Profil de goût calculé à partir des films vus et de leurs notes.
///
/// Principe, pour chaque valeur d'un axe (ex. le genre « Thriller ») :
/// 1. chaque film vu donne un <b>signal</b> entre -1 et +1 :
///    - film noté : écart à MA note moyenne, divisé par 2 (un 5 quand je mets 3,5 en moyenne → +0,75) ;
///      on centre sur ma moyenne car chacun note à sa façon ;
///    - film vu mais pas noté : petit signal positif (je l'ai choisi, donc il m'attirait) ;
/// 2. l'<b>affinité</b> = somme des signaux / (nombre de films + lissage).
///    Le lissage évite qu'un réalisateur vu une seule fois, avec un 5, écrase un réalisateur vu dix fois avec des 4,5.
/// </summary>
public sealed class TasteProfile
{
    /// <summary>Signal d'un film vu sans note.</summary>
    public const double UnratedSignal = 0.1;

    /// <summary>Nombre de films « fictifs » neutres ajoutés à chaque valeur (lissage bayésien).</summary>
    public const double Smoothing = 2;

    /// <summary>En dessous de ce nombre de notes, la moyenne personnelle n'est pas fiable : on centre sur 3.</summary>
    public const int MinRatingsForPersonalMean = 5;

    public const double NeutralRating = 3.0;

    /// <summary>« Pas pour moi » : signal négatif, plus faible qu'une mauvaise note (le film n'a pas été vu).</summary>
    public const double NotInterestedSignal = -0.4;

    /// <summary>« À voir » : léger signal positif (le film m'attire).</summary>
    public const double ToWatchSignal = 0.15;

    private readonly Dictionary<TasteDimension, Dictionary<string, TasteWeight>> _weights;

    private TasteProfile(
        int filmCount,
        int ratedCount,
        double? averageRating,
        double referenceRating,
        Dictionary<TasteDimension, Dictionary<string, TasteWeight>> weights)
    {
        FilmCount = filmCount;
        RatedCount = ratedCount;
        AverageRating = averageRating;
        ReferenceRating = referenceRating;
        _weights = weights;
    }

    public int FilmCount { get; }
    public int RatedCount { get; }
    public double? AverageRating { get; }

    /// <summary>La note considérée comme « neutre » pour cet utilisateur (sa moyenne, ou 3).</summary>
    public double ReferenceRating { get; }

    public bool IsEmpty => FilmCount == 0;

    public IReadOnlyCollection<TasteWeight> WeightsFor(TasteDimension dimension) =>
        _weights.TryGetValue(dimension, out var map) ? map.Values : [];

    /// <summary>Affinité pour une valeur ; 0 (neutre) si elle n'apparaît dans aucun film vu.</summary>
    public double AffinityFor(TasteDimension dimension, string key) =>
        _weights.TryGetValue(dimension, out var map) && map.TryGetValue(key, out var w) ? w.Affinity : 0;

    /// <param name="watched">Films vus (Letterboxd ou « Déjà vu »).</param>
    /// <param name="hints">Films non vus mais marqués « À voir » ou « Pas pour moi » : ils orientent le profil
    /// sans compter comme films vus.</param>
    public static TasteProfile Build(IEnumerable<WatchedFilm> watched, IEnumerable<TasteHint>? hints = null)
    {
        ArgumentNullException.ThrowIfNull(watched);

        // Un même film ne compte qu'une fois.
        var films = watched.GroupBy(w => w.Film.Id).Select(g => g.First()).ToList();
        var ratings = films.Where(f => f.Rating is not null).Select(f => (double)f.Rating!.Value).ToList();
        double? average = ratings.Count > 0 ? ratings.Average() : null;
        var reference = ratings.Count >= MinRatingsForPersonalMean ? average!.Value : NeutralRating;

        var accumulators = new Dictionary<TasteDimension, Dictionary<string, Accumulator>>();
        foreach (var watchedFilm in films)
        {
            var signal = Signal(watchedFilm.Rating, reference);
            foreach (var (dimension, key) in KeysOf(watchedFilm.Film))
            {
                if (!accumulators.TryGetValue(dimension, out var map))
                {
                    accumulators[dimension] = map = new Dictionary<string, Accumulator>(StringComparer.Ordinal);
                }

                if (!map.TryGetValue(key, out var acc))
                {
                    map[key] = acc = new Accumulator();
                }

                acc.Add(signal, watchedFilm.Rating);
            }
        }

        var seen = films.Select(f => f.Film.Id).ToHashSet();
        foreach (var hint in (hints ?? []).Where(h => !seen.Contains(h.Film.Id)).GroupBy(h => h.Film.Id).Select(g => g.First()))
        {
            foreach (var (dimension, key) in KeysOf(hint.Film))
            {
                if (!accumulators.TryGetValue(dimension, out var map))
                {
                    accumulators[dimension] = map = new Dictionary<string, Accumulator>(StringComparer.Ordinal);
                }

                if (!map.TryGetValue(key, out var acc))
                {
                    map[key] = acc = new Accumulator();
                }

                acc.AddHint(Math.Clamp(hint.Signal, -1, 1));
            }
        }

        var weights = accumulators.ToDictionary(
            d => d.Key,
            d => d.Value.ToDictionary(k => k.Key, k => k.Value.ToWeight(k.Key), StringComparer.Ordinal));

        return new TasteProfile(films.Count, ratings.Count, average, reference, weights);
    }

    /// <summary>Signal d'un film entre -1 et +1.</summary>
    public static double Signal(decimal? rating, double referenceRating) =>
        rating is { } r ? Math.Clamp(((double)r - referenceRating) / 2, -1, 1) : UnratedSignal;

    /// <summary>Toutes les valeurs d'un film, pour chaque axe (sans doublons).</summary>
    public static IEnumerable<(TasteDimension Dimension, string Key)> KeysOf(Film film)
    {
        ArgumentNullException.ThrowIfNull(film);

        foreach (var genre in film.Genres.Distinct())
        {
            yield return (TasteDimension.Genre, genre);
        }

        foreach (var director in film.Directors.Distinct())
        {
            yield return (TasteDimension.Director, director);
        }

        foreach (var country in film.Countries.Distinct())
        {
            yield return (TasteDimension.Country, country);
        }

        if (DecadeOf(film.Year) is { } decade)
        {
            yield return (TasteDimension.Decade, decade);
        }

        if (RuntimeBucketOf(film.RuntimeMinutes) is { } bucket)
        {
            yield return (TasteDimension.Runtime, bucket);
        }
    }

    /// <summary>« 1990 » pour un film de 1995.</summary>
    public static string? DecadeOf(int? year) =>
        year is { } y ? (y / 10 * 10).ToString(CultureInfo.InvariantCulture) : null;

    /// <summary>Tranches de durée : « lt90 », « 90-119 », « 120-149 », « 150+ ».</summary>
    public static string? RuntimeBucketOf(int? minutes) => minutes switch
    {
        null or <= 0 => null,
        < 90 => RuntimeBuckets.UnderNinety,
        < 120 => RuntimeBuckets.NinetyToTwoHours,
        < 150 => RuntimeBuckets.TwoHoursToTwoAndHalf,
        _ => RuntimeBuckets.OverTwoAndHalfHours,
    };

    private sealed class Accumulator
    {
        private double _signalSum;
        private double _ratingSum;
        private int _count;
        private int _ratedCount;
        private int _hintCount;

        /// <summary>Un indice (film non vu) pèse comme un demi-film dans la moyenne.</summary>
        private const double HintWeight = 0.5;

        public void AddHint(double signal)
        {
            _signalSum += signal;
            _hintCount++;
        }

        public void Add(double signal, decimal? rating)
        {
            _signalSum += signal;
            _count++;
            if (rating is { } r)
            {
                _ratingSum += (double)r;
                _ratedCount++;
            }
        }

        public TasteWeight ToWeight(string key) => new(
            key,
            _count,
            _ratedCount,
            _ratedCount > 0 ? _ratingSum / _ratedCount : null,
            _signalSum / (_count + (HintWeight * _hintCount) + Smoothing));
    }
}

public static class RuntimeBuckets
{
    public const string UnderNinety = "lt90";
    public const string NinetyToTwoHours = "90-119";
    public const string TwoHoursToTwoAndHalf = "120-149";
    public const string OverTwoAndHalfHours = "150+";

    public static readonly IReadOnlyList<string> All = [UnderNinety, NinetyToTwoHours, TwoHoursToTwoAndHalf, OverTwoAndHalfHours];
}
