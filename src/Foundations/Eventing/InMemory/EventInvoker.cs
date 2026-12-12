using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Foundations.Eventing;

internal sealed class EventInvoker<T>(IEnumerable<IIntegrationEventHandler<T>> handlers) : IEventInvoker
    where T : IIntegrationEvent
{
    public Type EventType => typeof(T);
    public async Task InvokeAsync(IIntegrationEvent message, CancellationToken cancellation)
    {
        foreach (var handler in handlers)
            await handler.HandleAsync((T)message, cancellation);
    }
}
