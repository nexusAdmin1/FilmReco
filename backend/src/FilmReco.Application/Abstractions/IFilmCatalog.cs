using FilmReco.Domain.Films;

namespace FilmReco.Application.Abstractions;

/// <summary>Catalogue de films externe (TMDB). Appelé uniquement depuis le backend.</summary>
public interface IFilmCatalog
{
    /// <summary>Recherche par titre, éventuellement restreinte à une année.</summary>
    Task<IReadOnlyList<FilmCandidate>> SearchAsync(string query, int? year, CancellationToken cancellationToken);

    /// <summary>Fiche complète (genres, réalisateurs, pays, durée). Null si le film n'existe pas.</summary>
    Task<Film?> GetDetailsAsync(TmdbId id, CancellationToken cancellationToken);

    /// <summary>Liste des genres (identifiant TMDB + nom localisé).</summary>
    Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(CancellationToken cancellationToken);

    /// <summary>Exploration du catalogue par critères (une page de 20 films).</summary>
    Task<IReadOnlyList<CatalogFilm>> DiscoverAsync(DiscoverQuery query, int page, CancellationToken cancellationToken);

    /// <summary>Films recommandés par TMDB à partir d'un film.</summary>
    Task<IReadOnlyList<CatalogFilm>> GetRecommendationsAsync(TmdbId id, CancellationToken cancellationToken);

    /// <summary>Compléments pour la fiche : casting, bande-annonce, note du public. Null si le film n'existe pas.</summary>
    Task<FilmExtras?> GetExtrasAsync(TmdbId id, CancellationToken cancellationToken);

    /// <summary>Où voir le film dans le pays configuré (abonnement, location, achat).</summary>
    Task<WatchAvailability> GetWatchProvidersAsync(TmdbId id, CancellationToken cancellationToken);

    /// <summary>Plateformes de streaming disponibles dans le pays configuré, les plus courantes d'abord.</summary>
    Task<IReadOnlyList<WatchProvider>> GetProvidersAsync(CancellationToken cancellationToken);

    /// <summary>Fiche d'une personne (réalisateur, acteur…) et sa filmographie. Null si elle n'existe pas.</summary>
    Task<PersonDetails?> GetPersonAsync(int personId, CancellationToken cancellationToken);

    /// <summary>Dates de sortie du film dans tous les pays (salles, numérique, DVD…), triées par date.</summary>
    Task<IReadOnlyList<ReleaseDate>> GetReleaseDatesAsync(TmdbId id, CancellationToken cancellationToken);
}

/// <summary>Types de sortie TMDB (https://developer.themoviedb.org/reference/movie-release-dates).</summary>
public enum ReleaseType
{
    Premiere = 1,
    TheatricalLimited = 2,
    Theatrical = 3,
    Digital = 4,
    Physical = 5,
    Tv = 6,
}

/// <param name="Country">Code ISO du pays.</param>
/// <param name="InMyRegion">Pays configuré (France par défaut).</param>
public sealed record ReleaseDate(ReleaseType Type, DateOnly Date, string Country, bool InMyRegion);

public sealed record PersonRef(int Id, string Name);

/// <param name="Role">Personnage joué, ou « Réalisation ».</param>
public sealed record PersonCredit(CatalogFilm Film, string? Role, bool AsDirector);

/// <param name="Department">Directing, Acting, Writing… (en anglais, tel que TMDB le renvoie).</param>
public sealed record PersonDetails(
    int Id,
    string Name,
    string? Biography,
    string? ProfilePath,
    string? Department,
    string? Birthday,
    string? PlaceOfBirth,
    IReadOnlyList<PersonCredit> Credits);

public sealed record CastMember(int Id, string Name, string? Character, string? ProfilePath);

public sealed record FilmExtras(
    string? Tagline,
    string? BackdropPath,
    double VoteAverage,
    int VoteCount,
    IReadOnlyList<CastMember> Cast,
    string? TrailerYoutubeKey,
    IReadOnlyList<PersonRef> Directors);

public sealed record WatchProvider(int Id, string Name, string? LogoPath);

/// <param name="Link">Page TMDB listant les offres (avec liens vers les plateformes).</param>
/// <param name="Subscription">Inclus dans un abonnement.</param>
/// <param name="Rent">Location.</param>
/// <param name="Buy">Achat.</param>
public sealed record WatchAvailability(
    string? Link,
    IReadOnlyList<WatchProvider> Subscription,
    IReadOnlyList<WatchProvider> Rent,
    IReadOnlyList<WatchProvider> Buy)
{
    public static readonly WatchAvailability None = new(null, [], [], []);
}

public sealed record CatalogGenre(int Id, string Name);

/// <summary>Film tel que listé par TMDB (sans réalisateurs, pays ni durée : il faut la fiche complète pour ça).</summary>
public sealed record CatalogFilm(
    TmdbId Id,
    string Title,
    string OriginalTitle,
    int? Year,
    string? PosterPath,
    IReadOnlyList<string> Genres,
    double VoteAverage,
    int VoteCount,
    double Popularity);

public enum DiscoverSort
{
    Popularity,
    Rating,
}

/// <param name="ReleaseTypes">
/// Si renseigné, ReleasedFrom/ReleasedTo portent sur les sorties de ces types (ex. sortie numérique),
/// et non sur la première sortie mondiale.
/// </param>
/// <param name="ReleaseInMyRegionOnly">Avec ReleaseTypes : seulement les sorties dans le pays configuré, sinon dans n'importe quel pays.</param>
public sealed record DiscoverQuery(
    int? GenreId = null,
    int? FromYear = null,
    int? ToYear = null,
    string? OriginCountry = null,
    int? MinRuntime = null,
    int? MaxRuntime = null,
    int MinVoteCount = 100,
    DiscoverSort Sort = DiscoverSort.Popularity,
    DateOnly? ReleasedFrom = null,
    DateOnly? ReleasedTo = null,
    IReadOnlyList<ReleaseType>? ReleaseTypes = null,
    bool ReleaseInMyRegionOnly = false);
