using System.Diagnostics;

namespace Joelitaire.Modules.Gameplay;

public sealed class GameplayCommandMeasurement : IDisposable
{
    private readonly string mode;
    private readonly string action;
    private readonly long started = Stopwatch.GetTimestamp();

    internal GameplayCommandMeasurement(string mode, string action)
    {
        this.mode = mode;
        this.action = action;
    }

    public string Outcome { get; set; } = "error";

    public void Dispose() => GameTelemetry.RecordCommand(mode, action, Outcome, started);
}
