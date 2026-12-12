using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Foundations.Eventing;

internal interface IEventInvoker
{
    Type EventType { get; }
    Task InvokeAsync(IIntegrationEvent message, CancellationToken cancellation);
}
