using System.Globalization;
using System.Text;

namespace FilmReco.Domain.Films;

/// <summary>Film candidat renvoyé par une recherche dans le catalogue (TMDB).</summary>
public sealed record FilmCandidate(TmdbId Id, string Title, string OriginalTitle, int? Year, double Popularity, string? PosterPath = null);

/// <summary>
/// Choisit, parmi les résultats d'une recherche, le film qui correspond à une ligne Letterboxd (titre + année).
/// Règles, de la plus sûre à la moins sûre :
/// 1. titre identique (titre ou titre original, sans accents ni ponctuation) et même année ;
/// 2. titre identique et année à ±1 (dates de sortie qui diffèrent selon les pays) ;
/// 3. même année et un seul résultat pour cette année.
/// Sinon : pas de correspondance, le film ira dans l'écran « films non reconnus ».
/// </summary>
public static class FilmMatcher
{
    public static FilmCandidate? FindBestMatch(string title, int? year, IReadOnlyList<FilmCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (candidates.Count == 0 || string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var wanted = Normalize(title);
        bool SameTitle(FilmCandidate c) => Normalize(c.Title) == wanted || Normalize(c.OriginalTitle) == wanted;

        var byPopularity = candidates.OrderByDescending(c => c.Popularity).ToList();

        if (year is null)
        {
            var sameTitle = byPopularity.Where(SameTitle).ToList();
            return sameTitle.Count == 1 ? sameTitle[0] : null;
        }

        return byPopularity.FirstOrDefault(c => SameTitle(c) && c.Year == year)
            ?? byPopularity.FirstOrDefault(c => SameTitle(c) && c.Year is { } y && Math.Abs(y - year.Value) == 1)
            ?? SingleOrNull(byPopularity.Where(c => c.Year == year));
    }

    private static FilmCandidate? SingleOrNull(IEnumerable<FilmCandidate> source)
    {
        using var e = source.GetEnumerator();
        if (!e.MoveNext()) return null;
        var first = e.Current;
        return e.MoveNext() ? null : first;
    }

    /// <summary>Minuscules, sans accents, « &amp; » → « and », ponctuation et espaces superflus retirés.</summary>
    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var decomposed = value.Replace("&", " and ", StringComparison.Ordinal).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = true;

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
                lastWasSpace = false;
            }
            else if (!lastWasSpace && (char.IsWhiteSpace(ch) || ch is '-' or ':' or '/'))
            {
                builder.Append(' ');
                lastWasSpace = true;
            }
        }

        return builder.ToString().TrimEnd();
    }
}
