using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal static class ApiHealthChecks
{
    internal static void AddApiHealthChecks(this WebApplicationBuilder builder)
    {
        builder.Services.AddHealthChecks().AddCheck<DatabaseMigrationsHealthCheck>("database-migrations")
            .AddAsyncCheck("sql", async cancellation =>
            {
                await using var connection = new SqlConnection(builder.Configuration.GetConnectionString("joelitaire"));
                await connection.OpenAsync(cancellation);
                return HealthCheckResult.Healthy();
            });
    }
}
