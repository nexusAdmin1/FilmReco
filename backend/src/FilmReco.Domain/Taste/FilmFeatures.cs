using FilmReco.Domain.Films;

namespace FilmReco.Domain.Taste;

/// <summary>
/// Caractéristiques d'un film candidat utilisées pour le score. Tout peut manquer :
/// un résultat de recherche TMDB n'a que les genres et l'année, une fiche complète a tout.
/// </summary>
public sealed record FilmFeatures(
    IReadOnlyCollection<string> Genres,
    IReadOnlyCollection<string> Directors,
    IReadOnlyCollection<string> Countries,
    int? Year,
    int? RuntimeMinutes,
    double? VoteAverage = null,
    int VoteCount = 0)
{
    public static FilmFeatures From(Film film, double? voteAverage = null, int voteCount = 0)
    {
        ArgumentNullException.ThrowIfNull(film);
        return new(film.Genres, film.Directors, film.Countries, film.Year, film.RuntimeMinutes, voteAverage, voteCount);
    }
}
