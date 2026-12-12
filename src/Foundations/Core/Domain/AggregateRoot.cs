namespace Joelitaire.Foundations.Core;

public abstract class AggregateRoot : IEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> events = [];
    public IReadOnlyList<IDomainEvent> DomainEvents => events;
    protected void Raise(IDomainEvent domainEvent) => events.Add(domainEvent);
    public void ClearDomainEvents() => events.Clear();
}
