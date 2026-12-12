using System.Diagnostics;
using System.Diagnostics.Metrics;
using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal static class RaceTelemetry
{
    private static readonly Meter Meter = new("Joelitaire.Ranked");
    private static readonly Gauge<int> QueueDepth = Meter.CreateGauge<int>("joelitaire.ranked.queue.depth");
    private static readonly Histogram<double> QueueWait = Meter.CreateHistogram<double>("joelitaire.ranked.queue.wait", "s");
    private static readonly Counter<long> Ready = Meter.CreateCounter<long>("joelitaire.ranked.ready.checks");
    private static readonly Counter<long> Recovery = Meter.CreateCounter<long>("joelitaire.ranked.recovery");

    internal static string Mode(bool ranked) => ranked ? "ranked_race" : "player_exhibition";

    internal static void QueueUpdated(int waiting) => QueueDepth.Record(waiting);
    internal static void Offered(DateTimeOffset? joined, DateTimeOffset now)
    {
        if (joined is { } at) QueueWait.Record(Math.Max(0, (now - at).TotalSeconds));
    }
    internal static void ReadyCheck(string outcome) => Ready.Add(1, new TagList { { "outcome", outcome } });
    internal static void Reconnect(string outcome) => Recovery.Add(1, new TagList { { "outcome", outcome } });

    internal static void Settle(RaceRoom room, PlayerRaceMatch? match, TimeProvider time)
    {
        if (room.CompletedAt is { } terminal)
            RecordSettlement(Mode(room.IsRanked), match?.Winner, match?.Host.Status, match?.Guest.Status, terminal, time);
    }

    internal static void Settle(BotMatchRecord record, TimeProvider time)
    {
        if (record.CompletedAt is { } terminal)
            RecordSettlement("bot_exhibition", record.Winner, record.PlayerStatus, record.BotStatus, terminal, time);
    }

    private static void RecordSettlement(string mode, string? winner, string? left, string? right,
        DateTimeOffset terminal, TimeProvider time)
    {
        var outcome = winner is null or "void" ? "void" :
            left == "completed" || right == "completed" ? "completed" :
            left == "timedOut" || right == "timedOut" ? "timeout" : "conceded";
        GameTelemetry.Settled(mode, outcome, terminal, time.GetUtcNow());
    }
}
