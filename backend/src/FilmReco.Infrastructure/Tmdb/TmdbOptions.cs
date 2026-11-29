namespace FilmReco.Infrastructure.Tmdb;

/// <summary>
/// Configuration TMDB. La clé ne doit JAMAIS être commitée :
/// en dev  : dotnet user-secrets set "Tmdb:ApiKey" "..." --project src/FilmReco.Api
/// en prod : variable d'environnement Tmdb__ApiKey
/// Accepte la « clé d'API » (v3) comme le « jeton d'accès en lecture » (v4, commence par « eyJ »).
/// </summary>
public sealed class TmdbOptions
{
    public const string SectionName = "Tmdb";

    public string ApiKey { get; set; } = string.Empty;

    public Uri BaseUrl { get; set; } = new("https://api.themoviedb.org/3/");

    /// <summary>Langue des fiches films (titres affichés).</summary>
    public string Language { get; set; } = "fr-FR";

    /// <summary>Langue de la recherche : Letterboxd exporte les titres en anglais.</summary>
    public string SearchLanguage { get; set; } = "en-US";

    /// <summary>Pays des offres de streaming (code ISO 3166-1).</summary>
    public string WatchRegion { get; set; } = "FR";
}
