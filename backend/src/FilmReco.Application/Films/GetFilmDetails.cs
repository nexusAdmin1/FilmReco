using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using FilmReco.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Films;

/// <param name="Dimension">genre, director, decade, country, runtime ou quality (note du public TMDB).</param>
/// <param name="Points">Points ajoutés (ou retirés) autour de 50.</param>
/// <param name="Keys">Les valeurs du film sur cet axe et mon affinité pour chacune (-1 à 1).</param>
public sealed record ScoreContribution(string Dimension, double Points, IReadOnlyList<KeyAffinity> Keys);

/// <summary>Ce que je sais déjà de ce film.</summary>
/// <param name="Mark">Marque FilmReco : toWatch, notInterested, seen.</param>
public sealed record FilmLibraryState(
    bool WatchedOnLetterboxd,
    decimal? LetterboxdRating,
    bool InLetterboxdWatchlist,
    string? Mark,
    decimal? MarkRating);

/// <summary>Fiche détaillée d'un film.</summary>
public sealed record FilmDetailsView(
    int TmdbId,
    string Title,
    string OriginalTitle,
    int? Year,
    int? RuntimeMinutes,
    string? PosterPath,
    string? BackdropPath,
    string? Tagline,
    string? Overview,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Directors,
    IReadOnlyList<string> Countries,
    IReadOnlyList<CastMember> Cast,
    IReadOnlyList<PersonRef> DirectorPeople,
    string? TrailerYoutubeKey,
    double? VoteAverage,
    WatchAvailability Availability,
    double Score,
    bool ProfileIsEmpty,
    IReadOnlyList<ScoreContribution> Breakdown,
    FilmLibraryState Library);

public sealed class GetFilmDetails(
    IFilmRecoDb db,
    IFilmCatalog catalog,
    FilmCache filmCache,
    TasteProfileLoader profileLoader,
    ICurrentUser currentUser)
{
    public async Task<FilmDetailsView> HandleAsync(int tmdbId, CancellationToken cancellationToken)
    {
        if (tmdbId <= 0) throw new InvalidInputException("Identifiant de film invalide.");
        var id = new TmdbId(tmdbId);

        var film = await filmCache.GetOrFetchAsync(id, cancellationToken) ?? throw new NotFoundException("Film introuvable.");
        await db.SaveChangesAsync(cancellationToken); // garde la fiche en cache si elle vient d'être récupérée

        var extrasTask = Tmdb.OrDefaultAsync(() => catalog.GetExtrasAsync(id, cancellationToken), null);
        var availabilityTask = Tmdb.OrDefaultAsync(() => catalog.GetWatchProvidersAsync(id, cancellationToken), WatchAvailability.None);
        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var extras = await extrasTask;
        var availability = await availabilityTask;

        var breakdown = AffinityScorer.Explain(profile, FilmFeatures.From(film, extras?.VoteAverage, extras?.VoteCount ?? 0));
        var contributions = breakdown.Items
            .Select(i => new ScoreContribution(i.Dimension.ToString().ToLowerInvariant(), Math.Round(i.Points, 1), i.Keys))
            .ToList();
        if (breakdown.QualityPoints is { } quality)
        {
            contributions.Add(new ScoreContribution("quality", Math.Round(quality, 1), []));
        }

        var entry = await db.LibraryEntries.AsNoTracking()
            .Where(e => e.UserId == currentUser.Id && e.TmdbId == id
                && (e.Status == MatchStatus.Matched || e.Status == MatchStatus.ManuallyMatched))
            .Select(e => new { e.Watched, e.Rating, e.InWatchlist })
            .FirstOrDefaultAsync(cancellationToken);
        var mark = await db.FilmMarks.AsNoTracking()
            .FirstOrDefaultAsync(m => m.UserId == currentUser.Id && m.TmdbId == id, cancellationToken);

        return new FilmDetailsView(
            film.Id.Value,
            film.Title,
            film.OriginalTitle,
            film.Year,
            film.RuntimeMinutes,
            film.PosterPath,
            extras?.BackdropPath,
            extras?.Tagline,
            film.Overview,
            film.Genres,
            film.Directors,
            film.Countries,
            extras?.Cast ?? [],
            extras?.Directors ?? [],
            extras?.TrailerYoutubeKey,
            extras is { VoteCount: > 0 } ? Math.Round(extras.VoteAverage, 1) : null,
            availability,
            Math.Round(breakdown.Score.Value, 1),
            profile.IsEmpty,
            contributions,
            new FilmLibraryState(
                entry?.Watched ?? false,
                entry?.Rating,
                entry?.InWatchlist ?? false,
                mark is null ? null : MarkNames.Of(mark.Kind),
                mark?.Rating));
    }
}
