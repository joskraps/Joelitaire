using Hangfire;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Joelitaire.Foundations.Jobs;

internal sealed class JobsHealth(JobStorage storage) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken) =>
        Task.FromResult(storage.GetMonitoringApi().Servers().Count > 0
            ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("No active Hangfire worker."));
}
