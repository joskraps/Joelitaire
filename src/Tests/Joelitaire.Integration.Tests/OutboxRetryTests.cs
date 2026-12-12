using System.Data;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class OutboxRetryTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task An_unrecognized_event_is_retried_and_is_not_marked_as_processed()
    {
        using var client = fixture.CreatePlayerClient();
        await client.GetAsync("/alive").StatusAsync(System.Net.HttpStatusCode.OK);
        await using var sql = new SqlConnection(fixture.ConnectionString);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await sql.OpenAsync(cancellation.Token);
        using var command = sql.CreateCommand();
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = Guid.NewGuid();
        command.CommandText = """
            INSERT dbo.EventOutbox (Id, Type, Payload, CreatedAt, NextAttemptAt, Attempts)
            VALUES (@id, N'unknown.coverage.event', N'{}', SYSUTCDATETIME(), SYSUTCDATETIME(), 0);
            """;
        await command.ExecuteNonQueryAsync(cancellation.Token);

        try
        {
            command.CommandText = """
                SELECT COUNT(*) FROM dbo.EventOutbox
                WHERE Id = @id AND Attempts > 0 AND ProcessedAt IS NULL AND NextAttemptAt > CreatedAt;
                """;
            while ((int)(await command.ExecuteScalarAsync(cancellation.Token))! != 1)
                await Task.Delay(100, cancellation.Token);
        }
        finally
        {
            command.CommandText = "DELETE FROM dbo.EventOutbox WHERE Id = @id;";
            await command.ExecuteNonQueryAsync();
        }
    }
}
