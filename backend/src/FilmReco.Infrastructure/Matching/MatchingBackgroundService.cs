using FilmReco.Application.Import;
using FilmReco.Domain.Library;
using FilmReco.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FilmReco.Infrastructure.Matching;

/// <summary>
/// Traite la file de rapprochement TMDB. Au démarrage, reprend aussi les imports interrompus
/// (films restés « en attente » si l'application a été arrêtée en cours de route).
/// </summary>
internal sealed partial class MatchingBackgroundService(
    ChannelMatchingQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<MatchingBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ResumePendingAsync(stoppingToken);

        await foreach (var userId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<MatchPendingEntries>();
                await handler.HandleAsync(userId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                LogMatchingFailed(logger, ex);
            }
        }
    }

    private async Task ResumePendingAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FilmRecoDbContext>();
            var users = await db.LibraryEntries
                .Where(e => e.Status == MatchStatus.Pending)
                .Select(e => e.UserId)
                .Distinct()
                .ToListAsync(stoppingToken);

            foreach (var user in users)
            {
                queue.Enqueue(user);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogMatchingFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Échec du rapprochement TMDB")]
    private static partial void LogMatchingFailed(ILogger logger, Exception exception);
}
