using Joelitaire.Foundations.Core;

namespace Joelitaire.Foundations.Eventing.Abstractions;

public interface IIntegrationEvent : IDomainEvent
{
    Guid Id { get; }
}
