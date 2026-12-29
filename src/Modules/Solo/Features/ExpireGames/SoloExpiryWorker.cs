using Joelitaire.Foundations.Core;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal sealed class SoloExpiryWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<SoloExpiryWorker> logger, AccountDeletionBarrier barrier)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var operation = await barrier.EnterAsync(false, stoppingToken);
                await using var scope = scopes.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<SoloDb>();
                var now = time.GetUtcNow();
                var expired = await database.Games
                    .Where(game => game.Outcome == "inProgress" && game.Deadline <= now)
                    .OrderBy(game => game.Deadline).Take(50).ToListAsync(stoppingToken);

                foreach (var row in expired)
                {
                    var game = row.RestoreRankedOrVoid(now);
                    if (game is not null && !game.Expire(now))
                        continue;

                    if (game is not null) row.Save(game, game.Read(now), now);
                    try
                    {
                        await database.SaveChangesAsync(stoppingToken);
                        SoloTelemetry.RecordSettlement(row, time);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        // Another request settled this row. Reload the next batch with a fresh context.
                        break;
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(error, "Could not expire timed solo games.");
            }
        }
    }
}
