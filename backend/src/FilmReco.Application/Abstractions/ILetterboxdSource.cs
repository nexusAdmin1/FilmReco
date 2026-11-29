namespace FilmReco.Application.Abstractions;

/// <summary>
/// Source des données Letterboxd. Implémentation actuelle : le ZIP d'export (Settings › Data).
/// Une implémentation via l'API Letterboxd pourra s'ajouter plus tard.
/// </summary>
public interface ILetterboxdSource
{
    /// <exception cref="Common.InvalidInputException">Archive illisible, trop volumineuse ou sans CSV attendu.</exception>
    Task<LetterboxdExport> ReadAsync(Stream archive, CancellationToken cancellationToken);
}

/// <param name="HasWatchlist">L'export contient watchlist.csv : il fait foi (un film absent en a été retiré).</param>
public sealed record LetterboxdExport(
    IReadOnlyList<LetterboxdWatched> Watched,
    IReadOnlyList<LetterboxdRating> Ratings,
    IReadOnlyList<LetterboxdDiaryEntry> Diary,
    IReadOnlyList<LetterboxdWatchlistItem> Watchlist,
    bool HasWatchlist = true);

public sealed record LetterboxdWatched(string Name, int? Year, string? Uri, DateOnly? Date);

public sealed record LetterboxdRating(string Name, int? Year, string? Uri, decimal Rating, DateOnly? Date);

public sealed record LetterboxdDiaryEntry(string Name, int? Year, DateOnly? WatchedDate, decimal? Rating);

public sealed record LetterboxdWatchlistItem(string Name, int? Year, string? Uri);
