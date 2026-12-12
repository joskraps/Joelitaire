using System.Linq.Expressions;
using Hangfire;
using Hangfire.Common;

namespace Joelitaire.Foundations.Jobs;

internal sealed class HangfireScheduler(IBackgroundJobClient jobs, IRecurringJobManager recurring) : IJobScheduler
{
    public string Enqueue<T>(Expression<Func<T, Task>> call) => jobs.Enqueue(call);
    public string Schedule<T>(Expression<Func<T, Task>> call, TimeSpan delay) => jobs.Schedule(call, delay);
    public void Recurring<T>(string name, Expression<Func<T, Task>> call, string cron) =>
        recurring.AddOrUpdate(name, Job.FromExpression(call), cron);
}
