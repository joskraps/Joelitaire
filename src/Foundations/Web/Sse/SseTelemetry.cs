using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Joelitaire.Foundations.Web;

internal static class SseTelemetry
{
    private static readonly Meter Meter = new("Joelitaire.Realtime");
    private static readonly UpDownCounter<long> Streams = Meter.CreateUpDownCounter<long>("joelitaire.sse.streams.active");
    private static readonly Counter<long> Publishes = Meter.CreateCounter<long>("joelitaire.sse.publish");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("joelitaire.sse.publish.duration", "s");
    private static readonly Counter<long> Dropped = Meter.CreateCounter<long>("joelitaire.sse.buffer.dropped");

    internal static void Opened() => Streams.Add(1);
    internal static void Closed() => Streams.Add(-1);
    internal static void BufferDropped() => Dropped.Add(1);

    internal static void Published(string outcome, long started)
    {
        var tags = new TagList { { "outcome", outcome } };
        Publishes.Add(1, tags);
        Duration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
    }
}
