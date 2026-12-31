using Joelitaire.Modules.Gameplay;
using Joelitaire.Foundations.Core;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Modules.Race;

internal sealed class BotMatchWorker(TimeProvider time, BotMatchStore matches, RealtimePublisher realtime, IGameModeAvailability modes,
    ILogger<BotMatchWorker> logger, OperationBarrier barrier) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!modes.Get(GameMode.SameDealRace).Playable)
                continue;
            try
            {
                using var operation = await barrier.EnterAsync(false, stoppingToken);
                foreach (var (owner, view) in await matches.AdvanceAsync(stoppingToken))
                    await realtime.PublishAsync(owner, new(Guid.NewGuid(), "race.bot", view), stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Could not advance or publish Bot Exhibition updates");
            }
        }
    }
}
