using Joelitaire.Foundations.Eventing.Abstractions;
using Joelitaire.Foundations.Shared;
using Joelitaire.Foundations.Web;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Modules.Solo;

internal sealed class NotifySoloCompletion(RealtimePublisher realtime, ILogger<NotifySoloCompletion> logger)
    : IIntegrationEventHandler<SoloCompleted>
{
    public Task HandleAsync(SoloCompleted message, CancellationToken cancellation)
    {
        logger.LogInformation("Audit {Action} for game {GameId}.", AuditActions.GameCompleted, message.GameId);
        return realtime.PublishAsync(message.PlayerId,
            new RealtimeMessage(message.Id, "solo.completed", new { message.GameId, message.Outcome }), cancellation);
    }
}
