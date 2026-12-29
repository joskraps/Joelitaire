using Joelitaire.Foundations.Core;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Modules.Race;

internal sealed class PlayerRaceWorker(TimeProvider time, PlayerRaceStore store, GameModeAvailability modes, ILogger<PlayerRaceWorker> logger, AccountDeletionBarrier barrier)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var exhibition = modes.Get(GameMode.SameDealRace).Playable;
            var ranked = modes.Get(GameMode.RankedRace).Playable;
            if (!exhibition && !ranked)
                continue;
            try
            {
                using var operation = await barrier.EnterAsync(false, stoppingToken);
                await store.AdvanceAsync(stoppingToken, exhibition, ranked);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Could not advance Player Exhibition races");
            }
        }
    }
}
