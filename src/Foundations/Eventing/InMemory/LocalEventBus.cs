using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Foundations.Eventing;

internal sealed class LocalEventBus(IEnumerable<IEventInvoker> invokers) : IEventBus
{
    public Task PublishAsync(IIntegrationEvent message, CancellationToken cancellation) =>
        invokers.Single(invoker => invoker.EventType == message.GetType()).InvokeAsync(message, cancellation);
}
