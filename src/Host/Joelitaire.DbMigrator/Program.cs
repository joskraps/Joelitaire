using Joelitaire.Migrations.SqlServer;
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
LocalConfiguration.AddLocalSettings(builder.Configuration);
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
    await DatabaseMigrationRunner.RunAsync(builder.Configuration, host.Services, logger, apply, stopping.Token);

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
