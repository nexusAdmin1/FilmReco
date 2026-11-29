namespace FilmReco.Application.Ranking;

/// <summary>Film classé par affinité, prêt à afficher.</summary>
public sealed record RankedFilm(
    int TmdbId,
    string Title,
    string OriginalTitle,
    int? Year,
    int? RuntimeMinutes,
    string? PosterPath,
    string? Overview,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Directors,
    IReadOnlyList<string> Countries,
    double Score,
    IReadOnlyList<RankingReason> Reasons,
    bool InWatchlist,
    IReadOnlyList<string> SimilarTo,
    string? Mark);

/// <summary>Noms des marques côté API (camelCase, comme le reste du JSON).</summary>
public static class MarkNames
{
    public const string ToWatch = "toWatch";
    public const string NotInterested = "notInterested";
    public const string Seen = "seen";

    public static string Of(Domain.Library.MarkKind kind) => kind switch
    {
        Domain.Library.MarkKind.ToWatch => ToWatch,
        Domain.Library.MarkKind.NotInterested => NotInterested,
        _ => Seen,
    };

    public static Domain.Library.MarkKind? Parse(string? name) => name switch
    {
        ToWatch => Domain.Library.MarkKind.ToWatch,
        NotInterested => Domain.Library.MarkKind.NotInterested,
        Seen => Domain.Library.MarkKind.Seen,
        _ => null,
    };
}

/// <param name="Dimension">genre, director, decade, country ou runtime.</param>
/// <param name="Key">La valeur concernée (ex. « Michael Mann »).</param>
public sealed record RankingReason(string Dimension, string Key);
