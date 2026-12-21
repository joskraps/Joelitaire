using Joelitaire.Foundations.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Foundations.Eventing;

internal sealed class OutboxDispatcherHostedService(
    IServiceScopeFactory scopes, ILogger<OutboxDispatcherHostedService> logger, AccountDeletionBarrier barrier) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var operation = await barrier.EnterAsync(false, stoppingToken);
                await using var scope = scopes.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<OutboxDispatcher>();
                if (await dispatcher.DispatchAsync(stoppingToken))
                    continue;
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(error, "Outbox dispatch iteration failed.");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
