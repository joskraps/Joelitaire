namespace Joelitaire.Foundations.Eventing.Abstractions;

public interface IEventBus
{
    Task PublishAsync(IIntegrationEvent message, CancellationToken cancellation);
}
