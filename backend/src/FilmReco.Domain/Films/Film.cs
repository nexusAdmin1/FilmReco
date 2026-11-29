namespace FilmReco.Domain.Films;

/// <summary>
/// Fiche film, copie locale (cache) des données TMDB utiles au profil de goût.
/// Partagée entre tous les utilisateurs : ce n'est pas une donnée personnelle.
/// </summary>
public sealed class Film
{
    private Film() { } // EF Core

    public Film(
        TmdbId id,
        string title,
        string originalTitle,
        int? year,
        int? runtimeMinutes,
        string? posterPath,
        IEnumerable<string> genres,
        IEnumerable<string> directors,
        IEnumerable<string> countries,
        DateTimeOffset fetchedAt,
        string? overview = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Id = id;
        Title = title;
        OriginalTitle = string.IsNullOrWhiteSpace(originalTitle) ? title : originalTitle;
        Year = year;
        RuntimeMinutes = runtimeMinutes;
        PosterPath = posterPath;
        Genres = [.. genres];
        Directors = [.. directors];
        Countries = [.. countries];
        FetchedAt = fetchedAt;
        Overview = string.IsNullOrWhiteSpace(overview) ? null : overview.Trim();
    }

    public TmdbId Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string OriginalTitle { get; private set; } = string.Empty;
    public int? Year { get; private set; }
    public int? RuntimeMinutes { get; private set; }

    /// <summary>Chemin relatif de l'affiche TMDB (ex. « /abc.jpg »).</summary>
    public string? PosterPath { get; private set; }

    public List<string> Genres { get; private set; } = [];
    public List<string> Directors { get; private set; } = [];

    /// <summary>Codes pays ISO 3166-1 des pays de production.</summary>
    public List<string> Countries { get; private set; } = [];

    /// <summary>Synopsis (dans la langue configurée pour TMDB).</summary>
    public string? Overview { get; private set; }

    public DateTimeOffset FetchedAt { get; private set; }
}
