using System.Linq.Expressions;

namespace Joelitaire.Foundations.Jobs;

public interface IJobScheduler
{
    string Enqueue<T>(Expression<Func<T, Task>> call);
    string Schedule<T>(Expression<Func<T, Task>> call, TimeSpan delay);
    void Recurring<T>(string name, Expression<Func<T, Task>> call, string cron);
}
