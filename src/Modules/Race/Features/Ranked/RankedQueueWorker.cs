using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Modules.Race;

internal sealed class RankedQueueWorker(IServiceScopeFactory scopes, GameModeAvailability modes,
    ILogger<RankedQueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!modes.Get(GameMode.RankedRace).Playable) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<RankedMatchmaking>().TickAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Ranked queue update failed.");
            }
        }
    }
}
