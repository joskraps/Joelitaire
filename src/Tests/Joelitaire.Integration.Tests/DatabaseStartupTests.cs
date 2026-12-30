using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class DatabaseStartupTests
{
    [SqlServerFact]
    public async Task Migrator_previews_and_reapplies_a_single_pending_migration()
    {
        var fixture = new ApiFixture();
        await using var factoryLifetime = new ApiFixtureLifetime(fixture);
        await fixture.InitializeAsync();
        const string selectPending = """
            SELECT COUNT(*) FROM dbo.__RaceMigrationsHistory
            WHERE MigrationId = '20261211192440_AddRankedQueueJoinTime';
            """;
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await using var command = sql.CreateCommand();
        command.CommandText = selectPending;
        Assert.Equal(1, (int)(await command.ExecuteScalarAsync())!);

        // This fixture owns its disposable database. Remove only the latest additive migration.
        command.CommandText = """
            ALTER TABLE dbo.RankedRaceQueue DROP COLUMN JoinedAt;
            DELETE FROM dbo.__RaceMigrationsHistory WHERE MigrationId = '20261211192440_AddRankedQueueJoinTime';
            """;
        // Keep the API's Ranked worker away from this deliberately outdated copy.
        using var api = fixture.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["GameModes:RankedRace"] = "false" })));
        await command.ExecuteNonQueryAsync();
        using var client = api.CreateClient();
        await client.GetAsync("/alive").StatusAsync(HttpStatusCode.OK);
        await client.GetAsync("/health").StatusAsync(HttpStatusCode.ServiceUnavailable);

        try
        {
            Assert.Equal(0, RunMigrator(fixture.ConnectionString, "list-pending"));
            command.CommandText = selectPending;
            Assert.Equal(0, (int)(await command.ExecuteScalarAsync())!);
            Assert.Equal(0, RunMigrator(fixture.ConnectionString, "apply"));
            Assert.Equal(1, (int)(await command.ExecuteScalarAsync())!);
            Assert.Equal(0, RunMigrator(fixture.ConnectionString, "apply"));
        }
        finally
        {
            // Restore the schema for any remaining tests even if an assertion failed.
            RunMigrator(fixture.ConnectionString, "apply");
        }
    }

    [Fact]
    public void Migrator_rejects_invalid_arguments_and_an_implicit_target_database()
    {
        Assert.Equal(0, RunMigrator(null, "--help"));
        Assert.Equal(1, RunMigrator(null, "unsupported"));
        Assert.Equal(1, RunMigrator(null, "apply"));
        Assert.Equal(1, RunMigrator("Server=localhost", "apply"));
    }

    private sealed class ApiFixtureLifetime(ApiFixture fixture) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await ((IAsyncLifetime)fixture).DisposeAsync();
    }

    private static int RunMigrator(string? connection, params string[] args)
    {
        lock (ApiFixture.StartupEnvironment)
        {
            const string connectionKey = "ConnectionStrings__joelitaire";
            const string environmentKey = "DOTNET_ENVIRONMENT";
            var originalConnection = Environment.GetEnvironmentVariable(connectionKey);
            var originalEnvironment = Environment.GetEnvironmentVariable(environmentKey);
            try
            {
                Environment.SetEnvironmentVariable(connectionKey, connection);
                Environment.SetEnvironmentVariable(environmentKey, "Production");
                var entryPoint = Assembly.Load("Joelitaire.DbMigrator").EntryPoint!;
                return (int)entryPoint.Invoke(null, [args])!;
            }
            finally
            {
                Environment.SetEnvironmentVariable(connectionKey, originalConnection);
                Environment.SetEnvironmentVariable(environmentKey, originalEnvironment);
            }
        }
    }
}
