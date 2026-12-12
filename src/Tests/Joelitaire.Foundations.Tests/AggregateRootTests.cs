using Joelitaire.Foundations.Core;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class AggregateRootTests
{
    [Fact]
    public void Aggregate_preserves_event_order_until_the_outbox_clears_the_events()
    {
        var aggregate = new TestAggregate();
        var first = new Changed(1);
        var second = new Changed(2);
        aggregate.Record(first);
        aggregate.Record(second);
        Assert.Equal(new IDomainEvent[] { first, second }, aggregate.DomainEvents);

        aggregate.ClearDomainEvents();

        Assert.Empty(aggregate.DomainEvents);
    }

    private sealed record Changed(int Value) : IDomainEvent;

    private sealed class TestAggregate : AggregateRoot
    {
        internal void Record(IDomainEvent change) => Raise(change);
    }
}
