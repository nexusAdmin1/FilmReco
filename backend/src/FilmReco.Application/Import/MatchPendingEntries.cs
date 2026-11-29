using FilmReco.Application.Abstractions;
using FilmReco.Application.Films;
using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FilmReco.Application.Import;

/// <summary>
/// Rapproche de TMDB les films « en attente » d'un utilisateur, par lots.
/// Les appels TMDB d'un lot partent en parallèle ; la base est mise à jour à la fin de chaque lot,
/// ce qui permet au front d'afficher la progression.
/// </summary>
public sealed partial class MatchPendingEntries(
    IFilmRecoDb db,
    IFilmCatalog catalog,
    FilmCache filmCache,
    ILogger<MatchPendingEntries> logger)
{
    private const int BatchSize = 20;
    private const int MaxParallelCalls = 4;

    public async Task HandleAsync(UserId userId, CancellationToken cancellationToken)
    {
        while (true)
        {
            var batch = await db.LibraryEntries
                .Where(e => e.UserId == userId && e.Status == MatchStatus.Pending)
                .OrderBy(e => e.Title)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                return;
            }

            var matches = new Dictionary<Guid, TmdbId?>();
            await Parallel.ForEachAsync(
                batch,
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelCalls, CancellationToken = cancellationToken },
                async (entry, ct) =>
                {
                    var id = await FindMatchAsync(entry, ct);
                    lock (matches)
                    {
                        matches[entry.Id] = id;
                    }
                });

            foreach (var entry in batch)
            {
                // Le DbContext n'est pas thread-safe : les fiches sont chargées une par une.
                if (matches[entry.Id] is { } id && await TryCacheFilmAsync(id, cancellationToken))
                {
                    entry.MatchAutomatically(id);
                }
                else
                {
                    entry.MarkUnmatched();
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<TmdbId?> FindMatchAsync(LibraryEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            var candidates = await catalog.SearchAsync(entry.Title, entry.Year, cancellationToken);
            if (candidates.Count == 0 && entry.Year is not null)
            {
                // L'année Letterboxd peut différer de la date de sortie TMDB : on retente sans année.
                candidates = await catalog.SearchAsync(entry.Title, null, cancellationToken);
            }

            return FilmMatcher.FindBestMatch(entry.Title, entry.Year, candidates)?.Id;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // TMDB indisponible malgré les nouvelles tentatives : le film passe en « non reconnu »,
            // il pourra être corrigé à la main plutôt que de bloquer tout l'import.
            LogSearchFailed(logger, ex, entry.Title, entry.Year);
            return null;
        }
    }

    private async Task<bool> TryCacheFilmAsync(TmdbId id, CancellationToken cancellationToken)
    {
        try
        {
            return await filmCache.GetOrFetchAsync(id, cancellationToken) is not null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogDetailsFailed(logger, ex, id.Value);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Recherche TMDB impossible pour « {Title} » ({Year})")]
    private static partial void LogSearchFailed(ILogger logger, Exception exception, string title, int? year);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Fiche TMDB {TmdbId} impossible à récupérer")]
    private static partial void LogDetailsFailed(ILogger logger, Exception exception, int tmdbId);
}
