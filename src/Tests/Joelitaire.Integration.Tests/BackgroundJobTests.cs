using System.Collections.Concurrent;
using System.Diagnostics;
using Hangfire;
using Joelitaire.Foundations.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class BackgroundJobTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Hangfire_records_both_successful_and_failed_job_attempts()
    {
        using var server = fixture.WithWebHostBuilder(_ => { });
        using var client = server.CreateClient();
        await using var scope = server.Services.CreateAsyncScope();
        var scheduler = scope.ServiceProvider.GetRequiredService<IJobScheduler>();
        var storage = scope.ServiceProvider.GetRequiredService<JobStorage>();
        var statuses = new ConcurrentQueue<ActivityStatusCode>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == JobsFoundation.Instrumentation,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity => statuses.Enqueue(activity.Status),
        };
        ActivitySource.AddActivityListener(listener);
        var succeeded = scheduler.Enqueue<ProbeJob>(job => job.SucceedAsync());
        var failed = scheduler.Enqueue<ProbeJob>(job => job.FailAsync());
        var scheduled = scheduler.Schedule<ProbeJob>(job => job.SucceedAsync(), TimeSpan.FromDays(1));
        var recurring = "coverage-" + Guid.NewGuid().ToString("N");
        scheduler.Recurring<ProbeJob>(recurring, job => job.SucceedAsync(), Cron.Yearly());
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        using var connection = storage.GetConnection();
        while (connection.GetJobData(succeeded)?.State != "Succeeded" || connection.GetJobData(failed)?.State != "Failed")
            await Task.Delay(100, cancellation.Token);

        Assert.Equal("Scheduled", connection.GetJobData(scheduled).State);
        Assert.Contains(ActivityStatusCode.Unset, statuses);
        Assert.Contains(ActivityStatusCode.Error, statuses);
    }

    public sealed class ProbeJob
    {
        public Task SucceedAsync() => Task.CompletedTask;
        [AutomaticRetry(Attempts = 0)]
        public Task FailAsync() => Task.FromException(new InvalidOperationException("Expected job failure."));
    }
}
