using FilmReco.Domain.Common;
using FilmReco.Domain.Films;

namespace FilmReco.Domain.Library;

/// <summary>
/// Un film de la bibliothèque Letterboxd d'un utilisateur : vu, noté et/ou dans la watchlist.
/// Identifié par (utilisateur, titre, année) tel qu'il apparaît dans l'export Letterboxd.
/// </summary>
public sealed class LibraryEntry
{
    private LibraryEntry() { } // EF Core

    public LibraryEntry(UserId userId, string title, int? year, string? letterboxdUri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Id = Guid.NewGuid();
        UserId = userId;
        Title = title.Trim();
        Year = year;
        LetterboxdUri = letterboxdUri;
        Status = MatchStatus.Pending;
    }

    public Guid Id { get; private set; }
    public UserId UserId { get; private set; }

    /// <summary>Titre tel qu'exporté par Letterboxd.</summary>
    public string Title { get; private set; } = string.Empty;

    public int? Year { get; private set; }
    public string? LetterboxdUri { get; private set; }

    public bool Watched { get; private set; }
    public DateOnly? LastWatchedOn { get; private set; }

    /// <summary>Note Letterboxd, de 0,5 à 5 par demi-étoile.</summary>
    public decimal? Rating { get; private set; }

    public bool InWatchlist { get; private set; }

    public MatchStatus Status { get; private set; }
    public TmdbId? TmdbId { get; private set; }

    public void MarkWatched(DateOnly? watchedOn)
    {
        Watched = true;
        if (watchedOn is { } date && (LastWatchedOn is null || date > LastWatchedOn))
        {
            LastWatchedOn = date;
        }
    }

    public void Rate(decimal rating)
    {
        if (rating is < 0.5m or > 5m || rating * 2 != decimal.Truncate(rating * 2))
        {
            throw new ArgumentOutOfRangeException(nameof(rating), rating, "La note doit aller de 0,5 à 5 par demi-étoile.");
        }

        Rating = rating;
        Watched = true;
    }

    public void AddToWatchlist() => InWatchlist = true;

    public void RemoveFromWatchlist() => InWatchlist = false;

    public void MatchAutomatically(TmdbId id) => SetMatch(id, MatchStatus.Matched);

    public void MatchManually(TmdbId id) => SetMatch(id, MatchStatus.ManuallyMatched);

    public void MarkUnmatched()
    {
        TmdbId = null;
        Status = MatchStatus.Unmatched;
    }

    public void Ignore()
    {
        TmdbId = null;
        Status = MatchStatus.Ignored;
    }

    private void SetMatch(TmdbId id, MatchStatus status)
    {
        TmdbId = id;
        Status = status;
    }
}
