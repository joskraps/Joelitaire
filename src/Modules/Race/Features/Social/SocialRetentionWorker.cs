using Joelitaire.Foundations.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Modules.Race;

internal sealed class SocialRetentionWorker(IServiceScopeFactory scopes, TimeProvider clock,
    AccountDeletionBarrier barrier, ILogger<SocialRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                using var operation = await barrier.EnterAsync(false, stoppingToken);
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<RaceDb>();
                var cutoff = clock.GetUtcNow().AddDays(-1);
                await db.SocialPresences.Where(row => row.LastSeen <= cutoff).ExecuteDeleteAsync(stoppingToken);
                await db.GameInvites.Where(row => row.ExpiresAt <= cutoff).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Could not clean up expired social records");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
