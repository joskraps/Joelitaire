using Joelitaire.Foundations.Jobs;
using Joelitaire.Foundations.Persistence;
using Joelitaire.Migrations.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args is ["--help" or "-h"])
{
    Console.WriteLine("Usage: Joelitaire.DbMigrator [list-pending | apply]");
    return 0;
}

if (args.Length > 1 || args.Length == 1 && args[0] is not ("list-pending" or "apply"))
{
    Console.Error.WriteLine("Expected list-pending or apply. Use --help for usage.");
    return 1;
}

var apply = args is [] or ["apply"];
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory,
    Args = [],
});
builder.Services.AddMigrationContexts(builder.Configuration);
using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Joelitaire.DbMigrator");
using var stopping = new CancellationTokenSource();
ConsoleCancelEventHandler cancel = (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    stopping.Cancel();
};
Console.CancelKeyPress += cancel;

try
{
    var connectionString = builder.Configuration.GetConnectionString("joelitaire");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Set ConnectionStrings__joelitaire to the target SQL Server database.");

    var target = new SqlConnectionStringBuilder(connectionString);
    if (string.IsNullOrWhiteSpace(target.DataSource) || string.IsNullOrWhiteSpace(target.InitialCatalog))
        throw new InvalidOperationException("The connection must specify a SQL Server and an explicit target database.");

    // This dedicated, unpooled session owns the lock across all EF contexts and Hangfire.
    target.Pooling = false;
    await using var connection = new SqlConnection(target.ConnectionString);
    await connection.OpenAsync(stopping.Token);
    if (apply)
        await MigrationLock.AcquireAsync(connection, stopping.Token);

    await using var scope = host.Services.CreateAsyncScope();
    foreach (var context in MigrationContexts.Resolve(scope.ServiceProvider))
    {
        if (!context.Database.GetMigrations().Any())
            throw new InvalidOperationException($"No SQL Server migrations were found for {context.GetType().Name}.");
        var pending = (await context.Database.GetPendingMigrationsAsync(stopping.Token)).ToArray();
        logger.LogInformation("{Context}: {Count} pending migrations.", context.GetType().Name, pending.Length);
        foreach (var migration in pending)
            logger.LogInformation("Pending migration {MigrationId}.", migration);
        if (apply && pending.Length > 0)
            await context.Database.MigrateAsync(stopping.Token);
    }

    if (apply)
    {
        stopping.Token.ThrowIfCancellationRequested();
        JobsFoundation.PrepareSchema(connection);
        logger.LogInformation("SQL Server migrations and Hangfire schema are current.");
    }

    return 0;
}
catch (Exception error)
{
    logger.LogError(error, "Database migration command failed.");
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancel;
}
