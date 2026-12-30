using Joelitaire.Api;
using Joelitaire.Foundations.Jobs;
using Joelitaire.Migrations.SqlServer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class ApiFixture : WebApplicationFactory<ApiAssembly>, IAsyncLifetime
{
    // The minimal host can read process-wide overrides before test configuration is applied.
    internal static readonly object StartupEnvironment = new();

    private readonly string databaseName = $"JoelitaireIntegrationTest_{Guid.NewGuid():N}";
    private SqlConnectionStringBuilder connection = null!;
    internal string ConnectionString => connection.ConnectionString;

    public async Task InitializeAsync()
    {
        connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_SQL_TEST_CONNECTION"))
        {
            InitialCatalog = databaseName,
        };
        var configuration = new ConfigurationManager { ["ConnectionStrings:joelitaire"] = connection.ConnectionString };
        var services = new ServiceCollection();
        services.AddMigrationContexts(configuration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        foreach (var context in MigrationContexts.Resolve(scope.ServiceProvider))
            await context.Database.MigrateAsync(timeout.Token);
        await using var sql = new SqlConnection(connection.ConnectionString);
        await sql.OpenAsync(timeout.Token);
        JobsFoundation.PrepareSchema(sql);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, TestClientAddressFilter>());
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:joelitaire"] = connection.ConnectionString,
            ["OpenTelemetryOptions:Enabled"] = "false",
            ["Serilog:MinimumLevel:Default"] = "Warning",
            ["GameModes:SameDealRace"] = "true",
            ["RaceLobbyPreview"] = "true",
            ["GameModes:RankedRace"] = "true",
            ["GameModes:PrivateCoop"] = "true",
            ["GameModes:SharedBoardCompetition"] = "true",
            ["GameModes:DailySolo"] = "true",
            ["GameModes:WeeklySolo"] = "true",
            ["Web:AllowedOrigins:0"] = "https://joelitaire.test",
        }));
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // The minimal host reads the database configuration before test overrides are applied.
        lock (StartupEnvironment)
        {
            const string key = "ConnectionStrings__joelitaire";
            var previous = Environment.GetEnvironmentVariable(key);
            try
            {
                Environment.SetEnvironmentVariable(key, connection.ConnectionString);
                return base.CreateHost(builder);
            }
            finally
            {
                Environment.SetEnvironmentVariable(key, previous);
            }
        }
    }

    public HttpClient CreatePlayerClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://joelitaire.test"),
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
        TestClientAddressFilter.Assign(client);
        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (connection is null)
            return;

        // The generated name contains only a fixed prefix and hexadecimal digits.
        await using var sql = new SqlConnection(new SqlConnectionStringBuilder(connection.ConnectionString)
            { InitialCatalog = "master" }.ConnectionString);
        await sql.OpenAsync();
        using var command = sql.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]; END";
        await command.ExecuteNonQueryAsync();
    }
}
