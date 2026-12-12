using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Joelitaire.Modules.Gameplay;

public static class GameTelemetry
{
    private static readonly Meter Meter = new("Joelitaire.Gameplay");
    private static readonly Counter<long> Commands = Meter.CreateCounter<long>("joelitaire.game.commands");
    private static readonly Histogram<double> CommandDuration = Meter.CreateHistogram<double>("joelitaire.game.command.duration", "s");
    private static readonly Counter<long> Lifecycle = Meter.CreateCounter<long>("joelitaire.game.lifecycle");
    private static readonly Histogram<double> Settlement = Meter.CreateHistogram<double>("joelitaire.game.settlement.duration", "s");

    public static GameplayCommandMeasurement MeasureCommand(string mode, string? action) => new(mode, action switch
    {
        "draw" or "move" or "undo" or "concede" or "recycle" => action,
        _ => "other",
    });

    internal static void RecordCommand(string mode, string action, string outcome, long started)
    {
        var tags = new TagList { { "mode", mode }, { "action", action }, { "outcome", outcome } };
        Commands.Add(1, tags);
        CommandDuration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
    }

    public static void Started(string mode) => Lifecycle.Add(1, new TagList { { "mode", mode }, { "outcome", "started" } });

    public static void Settled(string mode, string outcome, DateTimeOffset terminalAt, DateTimeOffset committedAt)
    {
        var tags = new TagList { { "mode", mode }, { "outcome", outcome } };
        Lifecycle.Add(1, tags);
        Settlement.Record(Math.Max(0, (committedAt - terminalAt).TotalSeconds), tags);
    }
}
