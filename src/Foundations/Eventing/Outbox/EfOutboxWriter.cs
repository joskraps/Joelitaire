using Joelitaire.Foundations.Eventing.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Foundations.Eventing;

internal sealed class EfOutboxWriter(IEventSerializer serializer, TimeProvider time) : IOutboxWriter
{
    public void Stage(object transactionContext, IIntegrationEvent message)
    {
        if (transactionContext is not DbContext database)
            throw new ArgumentException("The outbox requires the module's active EF Core context.", nameof(transactionContext));

        var rows = database.Set<OutboxMessage>();
        if (rows.Local.Any(row => row.Id == message.Id))
            return;

        var data = serializer.Serialize(message);
        var now = time.GetUtcNow();
        rows.Add(new OutboxMessage { Id = message.Id, Type = data.Type, Payload = data.Payload, CreatedAt = now, NextAttemptAt = now });
    }
}
