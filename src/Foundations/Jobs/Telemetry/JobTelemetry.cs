using System.Diagnostics;
using System.Diagnostics.Metrics;
using Hangfire.Common;
using Hangfire.Server;

namespace Joelitaire.Foundations.Jobs;

internal sealed class JobTelemetry : JobFilterAttribute, IServerFilter
{
    private static readonly ActivitySource Activities = new(JobsFoundation.Instrumentation);
    private static readonly Meter Meter = new(JobsFoundation.Instrumentation);
    private static readonly Counter<long> Attempts = Meter.CreateCounter<long>("jobs.attempts");

    public void OnPerforming(PerformingContext context) =>
        context.Items[typeof(JobTelemetry).FullName!] = Activities.StartActivity("job.perform");

    public void OnPerformed(PerformedContext context)
    {
        Attempts.Add(1, new KeyValuePair<string, object?>("outcome", context.Exception is null ? "completed" : "failed"));
        if (context.Items.TryGetValue(typeof(JobTelemetry).FullName!, out var value) && value is Activity activity)
        {
            if (context.Exception is not null)
                activity.SetStatus(ActivityStatusCode.Error);
            activity.Dispose();
        }
    }
}
