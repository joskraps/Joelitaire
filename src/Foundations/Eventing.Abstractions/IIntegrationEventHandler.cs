namespace Joelitaire.Foundations.Eventing.Abstractions;

public interface IIntegrationEventHandler<in T> where T : IIntegrationEvent
{
    Task HandleAsync(T message, CancellationToken cancellation);
}
