using OpenTelemetry.Metrics;

internal static class GameMetricViews
{
    internal static void Configure(MeterProviderBuilder metrics, bool useDefaultMeters)
    {
        if (useDefaultMeters)
            metrics.AddMeter("Joelitaire.Gameplay", "Joelitaire.Ranked");

        var latency = new ExplicitBucketHistogramConfiguration
        {
            Boundaries = [0.001, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60],
        };
        metrics.AddView("joelitaire.game.command.duration", latency)
            .AddView("joelitaire.game.settlement.duration", latency)
            .AddView("joelitaire.ranked.queue.wait", new ExplicitBucketHistogramConfiguration
            {
                Boundaries = [0.1, 0.5, 1, 2, 5, 10, 20, 30, 60, 120, 300, 600],
            });
    }
}
