using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.People;

/// <param name="MyRating">Ma note (Letterboxd ou « Déjà vu »), si j'en ai mis une.</param>
public sealed record PersonSeenFilm(int TmdbId, string Title, int? Year, string? PosterPath, string? Role, decimal? MyRating);

/// <param name="Department">directing, acting, writing…</param>
/// <param name="ToDiscover">Ses films que je n'ai pas vus, du plus au moins fait pour moi.</param>
public sealed record PersonView(
    int Id,
    string Name,
    string? ProfilePath,
    string? Biography,
    string? Department,
    string? Birthday,
    string? PlaceOfBirth,
    int FilmCount,
    IReadOnlyList<PersonSeenFilm> Seen,
    double? MyAverageRating,
    IReadOnlyList<RankedFilm> ToDiscover);

/// <summary>Page réalisateur / acteur : ce que j'ai vu de lui (et mes notes), ce qu'il me reste à voir.</summary>
public sealed class GetPerson(
    IFilmRecoDb db,
    IFilmCatalog catalog,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    ICurrentUser currentUser)
{
    /// <summary>En dessous, le film est trop confidentiel (court-métrage, apparition…) pour être utile.</summary>
    private const int MinVotes = 15;

    public async Task<PersonView> HandleAsync(int personId, CancellationToken cancellationToken)
    {
        if (personId <= 0) throw new InvalidInputException("Identifiant de personne invalide.");
        var person = await catalog.GetPersonAsync(personId, cancellationToken) ?? throw new NotFoundException("Personne introuvable.");

        // Un réalisateur est présenté par les films qu'il a réalisés, un acteur par ceux où il joue.
        var directing = person.Department == "Directing" || person.Credits.Count(c => c.AsDirector) >= 3;
        var credits = person.Credits
            .Where(c => c.AsDirector == directing && c.Film.Year is not null && c.Film.VoteCount >= MinVotes)
            .GroupBy(c => c.Film.Id)
            .Select(g => g.First())
            .ToList();

        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var ratings = await MyRatingsAsync(cancellationToken);

        var seen = credits
            .Where(c => snapshot.Watched.Contains(c.Film.Id))
            .OrderByDescending(c => ratings.GetValueOrDefault(c.Film.Id) ?? 0)
            .ThenByDescending(c => c.Film.Year)
            .Select(c => new PersonSeenFilm(c.Film.Id.Value, c.Film.Title, c.Film.Year, c.Film.PosterPath, c.Role, ratings.GetValueOrDefault(c.Film.Id)))
            .ToList();
        var rated = seen.Where(s => s.MyRating is not null).Select(s => (double)s.MyRating!.Value).ToList();

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var toDiscover = await ranker.RankAsync(
            profile,
            credits.Select(c => c.Film),
            snapshot,
            new RankingOptions(Limit: 30, DetailsBudget: 30),
            cancellationToken);

        return new PersonView(
            person.Id,
            person.Name,
            person.ProfilePath,
            person.Biography,
            person.Department?.ToLowerInvariant(),
            person.Birthday,
            person.PlaceOfBirth,
            credits.Count,
            seen,
            rated.Count > 0 ? Math.Round(rated.Average(), 2) : null,
            toDiscover);
    }

    private async Task<Dictionary<TmdbId, decimal?>> MyRatingsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var fromLetterboxd = await db.LibraryEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.TmdbId != null && e.Rating != null
                && (e.Status == MatchStatus.Matched || e.Status == MatchStatus.ManuallyMatched))
            .Select(e => new { e.TmdbId, e.Rating })
            .ToListAsync(cancellationToken);
        var fromMarks = await db.FilmMarks.AsNoTracking()
            .Where(m => m.UserId == userId && m.Kind == MarkKind.Seen && m.Rating != null)
            .Select(m => new { TmdbId = (TmdbId?)m.TmdbId, m.Rating })
            .ToListAsync(cancellationToken);

        var ratings = new Dictionary<TmdbId, decimal?>();
        foreach (var r in fromMarks.Concat(fromLetterboxd))
        {
            ratings[r.TmdbId!.Value] = r.Rating; // Letterboxd en dernier : il fait foi
        }

        return ratings;
    }
}
