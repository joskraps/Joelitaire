using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Joelitaire.Foundations.Web;

internal sealed class RealtimeStreams
{
    private readonly object gate = new();
    private readonly Dictionary<string, HashSet<Channel<RealtimeMessage>>> subscriptions = [];

    internal string Publish(string player, RealtimeMessage message)
    {
        lock (gate)
        {
            if (!subscriptions.TryGetValue(player, out var connections))
                return "no_subscriber";

            var failed = false;
            foreach (var connection in connections)
                if (!connection.Writer.TryWrite(message)) failed = true;
            return failed ? "failed" : "queued";
        }
    }

    internal async IAsyncEnumerable<SseItem<RealtimeMessage>> Read(string player,
        [EnumeratorCancellation] CancellationToken cancellation)
    {
        var channel = Channel.CreateBounded<RealtimeMessage>(new BoundedChannelOptions(32)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest
        }, _ => SseTelemetry.BufferDropped());
        lock (gate)
        {
            if (!subscriptions.TryGetValue(player, out var connections))
                subscriptions.Add(player, connections = []);
            if (connections.Count >= 8)
                yield break;
            connections.Add(channel);
        }

        SseTelemetry.Opened();
        try
        {
            yield return new SseItem<RealtimeMessage>(new(Guid.Empty, "connected", new { }), "connected");
            while (!cancellation.IsCancellationRequested)
            {
                using var heartbeat = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                heartbeat.CancelAfter(TimeSpan.FromSeconds(15));
                var hasData = false;
                try { hasData = await channel.Reader.WaitToReadAsync(heartbeat.Token); }
                catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { }

                if (!hasData)
                    yield return new SseItem<RealtimeMessage>(new(Guid.Empty, "heartbeat", new { }), "heartbeat");
                else
                    while (channel.Reader.TryRead(out var message))
                        yield return new SseItem<RealtimeMessage>(message, message.Type) { EventId = message.Id.ToString() };
            }
        }
        finally
        {
            SseTelemetry.Closed();
            lock (gate)
            {
                var active = subscriptions[player];
                active.Remove(channel);
                if (active.Count == 0) subscriptions.Remove(player);
            }
        }
    }
}
