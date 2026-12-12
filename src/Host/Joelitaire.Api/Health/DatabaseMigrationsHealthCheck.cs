using Joelitaire.Migrations.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal sealed class DatabaseMigrationsHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var pending = new Dictionary<string, object>();
        foreach (var database in MigrationContexts.Resolve(scope.ServiceProvider))
        {
            if (!database.Database.GetMigrations().Any())
                return HealthCheckResult.Unhealthy($"No SQL Server migrations were found for {database.GetType().Name}.");
            var migrations = (await database.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
            if (migrations.Length > 0)
                pending.Add(database.GetType().Name, migrations);
        }

        return pending.Count == 0 ? HealthCheckResult.Healthy() :
            HealthCheckResult.Unhealthy("Database migrations are pending. Run Joelitaire.DbMigrator.", data: pending);
    }
}
