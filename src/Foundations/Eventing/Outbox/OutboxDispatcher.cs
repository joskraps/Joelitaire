using System.Diagnostics;
using System.Diagnostics.Metrics;
using Joelitaire.Foundations.Eventing.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Joelitaire.Foundations.Eventing;

internal sealed class OutboxDispatcher(EventingDb database, IEventSerializer serializer, IEventBus bus,
    TimeProvider time, ILogger<OutboxDispatcher> logger)
{
    private static readonly ActivitySource Activities = new(EventingFoundation.Instrumentation);
    private static readonly Meter Meter = new(EventingFoundation.Instrumentation);
    private static readonly Counter<long> Attempts = Meter.CreateCounter<long>("events.attempts");
    private static readonly Histogram<double> Age = Meter.CreateHistogram<double>("events.age", "s");

    internal async Task<bool> DispatchAsync(CancellationToken cancellation)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellation);
        var now = time.GetUtcNow();
        var row = (await database.Outbox.FromSqlInterpolated($"""
            SELECT TOP (1) * FROM [EventOutbox] WITH (UPDLOCK, READPAST, ROWLOCK)
            WHERE [ProcessedAt] IS NULL AND [NextAttemptAt] <= {now}
            ORDER BY [NextAttemptAt], [Id]
            """).ToListAsync(cancellation)).SingleOrDefault();
        if (row is null)
            return false;

        using var activity = Activities.StartActivity("event.dispatch");
        activity?.SetTag("event.type", row.Type);
        row.Attempts++;
        try
        {
            if (!await database.Inbox.AnyAsync(item => item.Id == row.Id, cancellation))
            {
                await bus.PublishAsync(serializer.Deserialize(row.Type, row.Payload), cancellation);
                database.Inbox.Add(new InboxMessage(row.Id, time.GetUtcNow()));
            }
            row.ProcessedAt = time.GetUtcNow();
            Age.Record((row.ProcessedAt.Value - row.CreatedAt).TotalSeconds);
            Attempts.Add(1, new KeyValuePair<string, object?>("outcome", "completed"));
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            row.NextAttemptAt = now.AddSeconds(Math.Min(300, Math.Pow(2, Math.Min(9, row.Attempts))));
            activity?.SetStatus(ActivityStatusCode.Error);
            Attempts.Add(1, new KeyValuePair<string, object?>("outcome", "retry"));
            logger.LogWarning(error, "Event {EventId} ({EventType}) will be retried.", row.Id, row.Type);
        }

        await database.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return true;
    }
}
