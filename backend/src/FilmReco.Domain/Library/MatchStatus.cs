namespace FilmReco.Domain.Library;

public enum MatchStatus
{
    /// <summary>Pas encore cherché dans TMDB.</summary>
    Pending = 0,

    /// <summary>Rapproché automatiquement d'un film TMDB.</summary>
    Matched = 1,

    /// <summary>Aucun film TMDB trouvé avec certitude : à corriger à la main.</summary>
    Unmatched = 2,

    /// <summary>Rapproché à la main par l'utilisateur.</summary>
    ManuallyMatched = 3,

    /// <summary>Écarté par l'utilisateur (court-métrage absent de TMDB, série…).</summary>
    Ignored = 4,
}
