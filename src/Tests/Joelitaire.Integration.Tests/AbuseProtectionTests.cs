using System.Data;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class AbuseProtectionTests(ApiFixture fixture)
{
    private const string Social = "/api/social";
    private const string Queue = "/api/race/ranked/queue";

    [SqlServerFact]
    public async Task Player_limits_follow_identity_across_sessions_and_do_not_block_other_players()
    {
        using var player = fixture.CreatePlayerClient();
        using var anotherSession = fixture.CreatePlayerClient();
        using var peer = fixture.CreatePlayerClient();
        using var anonymous = fixture.CreatePlayerClient();
        var username = "rate_" + Guid.NewGuid().ToString("N");
        await player.RegisterAsync(username);
        await anotherSession.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);
        await peer.RegisterAsync();
        var peerId = await Id(peer);
        await anonymous.GetAsync(Social + "/search?username=missing").StatusAsync(HttpStatusCode.Unauthorized);
        for (var attempt = 0; attempt < 30; attempt++)
            await (attempt % 2 == 0 ? player : anotherSession).GetAsync(Social + "/search?username=missing").StatusAsync(HttpStatusCode.NotFound);
        using var search = await anotherSession.GetAsync(Social + "/search?username=missing");
        Assert.Equal(HttpStatusCode.TooManyRequests, search.StatusCode);
        Assert.NotNull(search.Headers.RetryAfter);
        await peer.GetAsync(Social + "/search?username=" + username).StatusAsync(HttpStatusCode.OK);

        var target = Social + $"/friends/{peerId}";
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await player.PostAsync(target + "/request", null).StatusAsync(HttpStatusCode.NoContent);
            await anotherSession.DeleteAsync(target).StatusAsync(HttpStatusCode.NoContent);
        }
        await anotherSession.PostAsync(Social + $"/friends/{peerId.ToUpperInvariant()}/request", null).StatusAsync(HttpStatusCode.TooManyRequests);
        for (var attempt = 0; attempt < 16; attempt++)
            await player.PostAsync(Social + $"/friends/missing-{attempt}/invite/coop", null).StatusAsync(HttpStatusCode.NotFound);
        using var limited = await anotherSession.PostAsync(Social + "/friends/other/request", null);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
        await player.PostAsync(Social + "/presence", null).StatusAsync(HttpStatusCode.NoContent);
        await player.GetAsync(Social).StatusAsync(HttpStatusCode.OK);

        for (var attempt = 0; attempt < 20; attempt++)
            await (attempt % 2 == 0 ? player : anotherSession).PostAsJsonAsync(Queue, new { action = "leave" }).StatusAsync(HttpStatusCode.OK);
        using var queue = await anotherSession.PostAsJsonAsync(Queue, new { action = "join" });
        Assert.Equal(HttpStatusCode.TooManyRequests, queue.StatusCode);
        Assert.NotNull(queue.Headers.RetryAfter);
        await player.GetAsync(Queue).StatusAsync(HttpStatusCode.OK);
        await peer.PostAsJsonAsync(Queue, new { action = "leave" }).StatusAsync(HttpStatusCode.OK);

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await player.PostAsync($"/api/race/rooms/{Guid.NewGuid()}/join", null).StatusAsync(HttpStatusCode.NotFound);
            await anotherSession.PostAsync($"/api/coop/{Guid.NewGuid()}/join", null).StatusAsync(HttpStatusCode.NotFound);
        }
        await player.PostAsync("/api/competition/", null).StatusAsync(HttpStatusCode.TooManyRequests);
        await peer.PostAsync("/api/coop/", null).StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Pending_request_and_recent_invitation_caps_are_persisted_and_atomic()
    {
        using var sender = fixture.CreatePlayerClient();
        using var recipient = fixture.CreatePlayerClient();
        await sender.RegisterAsync();
        await recipient.RegisterAsync();
        var senderId = await Id(sender);
        var recipientId = await Id(recipient);
        var path = Social + $"/friends/{recipientId}";
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var seed = connection.CreateCommand();
        seed.Parameters.Add("@sender", SqlDbType.NVarChar, 450).Value = senderId;
        seed.Parameters.Add("@recipient", SqlDbType.NVarChar, 450).Value = recipientId;
        seed.CommandText = """
            INSERT INTO [Friendships] ([Id], [SenderId], [RecipientId], [Accepted])
                SELECT CONVERT(nvarchar(64), NEWID()), @sender, CONVERT(nvarchar(450), NEWID()), 0
                FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15),(16),(17),(18),(19),(20)) AS ids(n);
            """;
        await seed.ExecuteNonQueryAsync();
        await sender.PostAsync(path + "/request", null).StatusAsync(HttpStatusCode.TooManyRequests);
        seed.CommandText = "DELETE FROM [Friendships] WHERE [SenderId] = @sender";
        await seed.ExecuteNonQueryAsync();
        await sender.PostAsync(path + "/request", null).StatusAsync(HttpStatusCode.NoContent);
        await recipient.PostAsync(Social + $"/friends/{senderId}/accept", null).StatusAsync(HttpStatusCode.NoContent);
        seed.CommandText = """
            INSERT INTO [GameInvites] ([Id], [SenderId], [RecipientId], [Mode], [ExpiresAt], [Status], [SenderSeen])
                SELECT NEWID(), @sender, @recipient, 'coop', DATEADD(minute, 5, SYSDATETIMEOFFSET()), 'declined', 0
                FROM (VALUES (1),(2),(3),(4),(5),(6),(7)) AS ids(n);
            """;
        await seed.ExecuteNonQueryAsync();
        var results = await Task.WhenAll(sender.PostAsync(path + "/invite/coop", null), sender.PostAsync(path + "/invite/race", null));
        var accepted = Assert.Single(results, result => result.StatusCode == HttpStatusCode.OK);
        var invite = (await accepted.JsonAsync()).GetProperty("id").GetGuid();
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.TooManyRequests).Dispose();
        await recipient.DeleteAsync(Social + $"/invitations/{invite}").StatusAsync(HttpStatusCode.NoContent);
        await sender.PostAsync(path + "/invite/competition", null).StatusAsync(HttpStatusCode.TooManyRequests);
        seed.CommandText = "UPDATE [GameInvites] SET [ExpiresAt] = DATEADD(second, -1, SYSDATETIMEOFFSET()) WHERE [SenderId] = @sender";
        await seed.ExecuteNonQueryAsync();
        await sender.PostAsync(path + "/invite/competition", null).StatusAsync(HttpStatusCode.OK);
    }

    private static async Task<string> Id(HttpClient client) =>
        (await (await client.GetAsync("/api/account/session")).JsonAsync()).GetProperty("id").GetString()!;
}
