namespace FilmReco.Application.Quiz;

public sealed record QuizOption(string Id, string Label, string Hint);

public sealed record QuizQuestion(string Id, string Title, IReadOnlyList<QuizOption> Options);

/// <summary>
/// Effet d'une réponse. Les genres sont désignés par leur identifiant TMDB (stable quelle que soit
/// la langue) et traduits en noms au moment du calcul.
/// </summary>
internal sealed record QuizEffect
{
    public IReadOnlyDictionary<int, double> GenreBonus { get; init; } = new Dictionary<int, double>();
    public IReadOnlyList<int> ExcludedGenres { get; init; } = [];
    public int? MaxRuntime { get; init; }
    public int? FromYear { get; init; }
    public int? ToYear { get; init; }

    /// <summary>« Découverte » : réalisateurs jamais vus, films très bien notés plutôt que populaires.</summary>
    public bool PreferNovelty { get; init; }

    /// <summary>« Valeur sûre » : on part des recommandations TMDB de mes films préférés.</summary>
    public bool FromFavorites { get; init; }
}

/// <summary>Les questions du questionnaire « Qu'est-ce qu'on regarde ce soir ? ».</summary>
internal static class QuizCatalog
{
    // Identifiants de genres TMDB (https://developer.themoviedb.org/reference/genre-movie-list).
    public const int Action = 28;
    public const int Adventure = 12;
    public const int Animation = 16;
    public const int Comedy = 35;
    public const int Documentary = 99;
    public const int Drama = 18;
    public const int Family = 10751;
    public const int Fantasy = 14;
    public const int History = 36;
    public const int Horror = 27;
    public const int Mystery = 9648;
    public const int Romance = 10749;
    public const int ScienceFiction = 878;
    public const int Thriller = 53;
    public const int War = 10752;

    private static readonly (QuizQuestion Question, IReadOnlyDictionary<string, QuizEffect> Effects)[] Entries =
    [
        Question("mood", "Quelle humeur ce soir ?",
            ("rire", "Envie de rire", "Comédies, rien de plombant",
                new QuizEffect { GenreBonus = Bonus((Comedy, 1), (Horror, -1), (War, -1)) }),
            ("frissons", "Des frissons", "Thriller, suspense, un peu de peur",
                new QuizEffect { GenreBonus = Bonus((Thriller, 1), (Horror, 0.8), (Mystery, 0.8)) }),
            ("emotion", "De l'émotion", "Un drame ou une belle histoire d'amour",
                new QuizEffect { GenreBonus = Bonus((Drama, 1), (Romance, 0.8)) }),
            ("evasion", "M'évader", "Science-fiction, fantastique, aventure",
                new QuizEffect { GenreBonus = Bonus((ScienceFiction, 1), (Fantasy, 1), (Adventure, 0.8)) }),
            ("reflechir", "Réfléchir", "Documentaire, histoire, sujet de société",
                new QuizEffect { GenreBonus = Bonus((Documentary, 1), (History, 0.8), (Drama, 0.5)) })),

        Question("animation", "Et l'animation ?",
            ("oui", "Volontiers", "Un film d'animation me va très bien",
                new QuizEffect { GenreBonus = Bonus((Animation, 0.5)) }),
            ("non", "Pas d'animation", "Uniquement des prises de vues réelles",
                new QuizEffect { ExcludedGenres = [Animation] }),
            ("peu-importe", "Peu importe", "Animation ou pas, selon mes goûts", new QuizEffect())),

        Question("time", "Combien de temps devant vous ?",
            ("court", "Pas trop long", "Moins d'1 h 40", new QuizEffect { MaxRuntime = 100 }),
            ("normal", "Une soirée normale", "Jusqu'à 2 h 10", new QuizEffect { MaxRuntime = 130 }),
            ("libre", "Toute la soirée", "Même une fresque de 3 h", new QuizEffect())),

        Question("era", "Plutôt quelle époque ?",
            ("classique", "Un classique", "Avant 1980", new QuizEffect { ToYear = 1979 }),
            ("moderne", "Années 80 à 2000", "De 1980 à 2009", new QuizEffect { FromYear = 1980, ToYear = 2009 }),
            ("recent", "Du récent", "Depuis 2010", new QuizEffect { FromYear = 2010 }),
            ("peu-importe", "Peu importe", "Toutes les époques", new QuizEffect())),

        Question("familiarity", "Valeur sûre ou découverte ?",
            ("valeur-sure", "Une valeur sûre", "Dans la lignée de mes films préférés", new QuizEffect { FromFavorites = true }),
            ("decouverte", "Une découverte", "Des réalisateurs que je n'ai jamais vus", new QuizEffect { PreferNovelty = true })),

        Question("company", "Avec qui ?",
            ("seul", "Seul", "Je choisis pour moi", new QuizEffect()),
            ("couple", "En couple", "Romance et comédie bienvenues",
                new QuizEffect { GenreBonus = Bonus((Romance, 0.6), (Comedy, 0.4), (Horror, -0.4)) }),
            ("amis", "Entre amis", "Action, comédie, frissons partagés",
                new QuizEffect { GenreBonus = Bonus((Comedy, 0.5), (Action, 0.6), (Horror, 0.3)) }),
            ("famille", "En famille", "Pour tous les âges, pas d'horreur",
                new QuizEffect { GenreBonus = Bonus((Animation, 0.6), (Family, 0.8), (Adventure, 0.5)), ExcludedGenres = [Horror] })),
    ];

    public static IReadOnlyList<QuizQuestion> Questions { get; } = [.. Entries.Select(e => e.Question)];

    /// <summary>Effet d'une réponse, ou <c>null</c> si la question ou l'option n'existe pas.</summary>
    public static QuizEffect? EffectOf(string questionId, string optionId) =>
        Entries.FirstOrDefault(e => e.Question.Id == questionId).Effects?.GetValueOrDefault(optionId);

    private static (QuizQuestion, IReadOnlyDictionary<string, QuizEffect>) Question(
        string id, string title, params (string Id, string Label, string Hint, QuizEffect Effect)[] options) =>
        (new QuizQuestion(id, title, [.. options.Select(o => new QuizOption(o.Id, o.Label, o.Hint))]),
         options.ToDictionary(o => o.Id, o => o.Effect, StringComparer.Ordinal));

    private static Dictionary<int, double> Bonus(params (int Genre, double Value)[] values) =>
        values.ToDictionary(v => v.Genre, v => v.Value);
}
