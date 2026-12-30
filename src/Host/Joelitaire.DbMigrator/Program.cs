using Joelitaire.Migrations.SqlServer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args is ["--help" or "-h"])
{
    WriteUsage();
    return 0;
}

var adminCommand = args is ["admin", "grant" or "revoke", _];
var accountId = Guid.Empty;
if (adminCommand ? !Guid.TryParseExact(args[2], "D", out accountId)
    : args is not ([] or ["list-pending" or "apply"]))
{
    WriteUsage();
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
    if (adminCommand)
    {
        await AdminRoleCommand.RunAsync(builder.Configuration, accountId, args[1] == "grant", stopping.Token);
        Console.WriteLine("Administrator membership is up to date.");
    }
    else
        await DatabaseMigrationRunner.RunAsync(builder.Configuration, host.Services, logger, apply, stopping.Token);

    return 0;
}
catch (Exception error)
{
    if (adminCommand)
        Console.Error.WriteLine(AdminRoleCommand.DescribeFailure(error));
    else
        logger.LogError(error, "Database migration command failed.");
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancel;
}

static void WriteUsage()
{
    Console.WriteLine("Usage: Joelitaire.DbMigrator [list-pending | apply]");
    Console.WriteLine("       Joelitaire.DbMigrator admin [grant | revoke] <account-id>");
}
