using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class SocialRetentionTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [SqlServerFact]
    public async Task Startup_cleanup_removes_old_social_records_and_preserves_recent_records()
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var seed = connection.CreateCommand();
        seed.CommandText = """
            INSERT INTO [SocialPresence] ([PlayerId], [LastSeen]) VALUES
                ('old-player', DATEADD(hour, -25, SYSDATETIMEOFFSET())),
                ('recent-player', SYSDATETIMEOFFSET());
            INSERT INTO [GameInvites] ([Id], [SenderId], [RecipientId], [Mode], [ExpiresAt], [Status], [SenderSeen]) VALUES
                (NEWID(), 'old-player', 'recipient', 'coop', DATEADD(hour, -25, SYSDATETIMEOFFSET()), 'accepted', 1),
                (NEWID(), 'recent-player', 'recipient', 'coop', DATEADD(minute, 5, SYSDATETIMEOFFSET()), 'pending', 0);
            """;
        await seed.ExecuteNonQueryAsync();
        using var client = fixture.CreatePlayerClient();
        await client.GetAsync("/api/status");
        await using var count = connection.CreateCommand();
        count.CommandText = "SELECT (SELECT COUNT(*) FROM [SocialPresence] WHERE [PlayerId] = 'old-player') + (SELECT COUNT(*) FROM [GameInvites] WHERE [SenderId] = 'old-player')";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while ((int)(await count.ExecuteScalarAsync(timeout.Token))! != 0)
            await Task.Delay(100, timeout.Token);
        count.CommandText = "SELECT (SELECT COUNT(*) FROM [SocialPresence] WHERE [PlayerId] = 'recent-player') + (SELECT COUNT(*) FROM [GameInvites] WHERE [SenderId] = 'recent-player')";
        Assert.Equal(2, (int)(await count.ExecuteScalarAsync())!);
    }
}
