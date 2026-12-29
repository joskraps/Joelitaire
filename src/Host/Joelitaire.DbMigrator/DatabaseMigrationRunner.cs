using Joelitaire.Foundations.Jobs;
using Joelitaire.Migrations.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal static class DatabaseMigrationRunner
{
    internal static async Task RunAsync(IConfiguration configuration, IServiceProvider services, ILogger logger,
        bool apply, CancellationToken cancellation)
    {
        var connectionString = configuration.GetConnectionString("joelitaire");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Set ConnectionStrings__joelitaire to the target SQL Server database.");

        var target = new SqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(target.DataSource) || string.IsNullOrWhiteSpace(target.InitialCatalog))
            throw new InvalidOperationException("The connection must specify a SQL Server and an explicit target database.");

        // This dedicated, unpooled session owns the lock across all EF contexts and Hangfire.
        target.Pooling = false;
        await using var connection = new SqlConnection(target.ConnectionString);
        await connection.OpenAsync(cancellation);
        if (apply)
            await MigrationLock.AcquireAsync(connection, cancellation);

        await using var scope = services.CreateAsyncScope();
        foreach (var context in MigrationContexts.Resolve(scope.ServiceProvider))
        {
            if (!context.Database.GetMigrations().Any())
                throw new InvalidOperationException($"No SQL Server migrations were found for {context.GetType().Name}.");
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellation)).ToArray();
            logger.LogInformation("{Context}: {Count} pending migrations.", context.GetType().Name, pending.Length);
            foreach (var migration in pending)
                logger.LogInformation("Pending migration {MigrationId}.", migration);
            if (apply && pending.Length > 0)
                await context.Database.MigrateAsync(cancellation);
        }

        if (apply)
        {
            cancellation.ThrowIfCancellationRequested();
            JobsFoundation.PrepareSchema(connection);
            logger.LogInformation("SQL Server migrations and Hangfire schema are current.");
        }
    }
}
