using System.Data;
using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class SocialEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Root = "/api/social";

    [SqlServerFact]
    public async Task Friends_and_invitations_are_private_idempotent_and_create_the_correct_rooms()
    {
        using var alice = fixture.CreatePlayerClient();
        using var bob = fixture.CreatePlayerClient();
        using var stranger = fixture.CreatePlayerClient();
        await alice.GetAsync(Root).StatusAsync(HttpStatusCode.Unauthorized);
        await alice.GetAsync("/api/modes").StatusAsync(HttpStatusCode.Unauthorized);
        await alice.RegisterAsync("alice_social");
        await bob.RegisterAsync("bob_social");
        await stranger.RegisterAsync("stranger_social");
        var modes = await (await alice.GetAsync("/api/modes")).JsonAsync();
        Assert.True(modes.GetProperty("sameDealRace").GetProperty("playable").GetBoolean());
        Assert.True(modes.GetProperty("privateCoop").GetProperty("playable").GetBoolean());
        Assert.True(modes.GetProperty("sharedBoardCompetition").GetProperty("playable").GetBoolean());
        var bobId = await FindAsync(alice, "BOB_social");
        var aliceId = await FindAsync(bob, "alice_social");
        await alice.GetAsync(Root + "/search?username=alice_social").StatusAsync(HttpStatusCode.NotFound);
        await alice.GetAsync(Root + "/search?username=").StatusAsync(HttpStatusCode.BadRequest);
        await alice.PostAsync(Root + $"/friends/{bobId}/invite/coop", null).StatusAsync(HttpStatusCode.NotFound);

        var outgoing = Root + $"/friends/{bobId}";
        var incoming = Root + $"/friends/{aliceId}";
        var requests = await Task.WhenAll(alice.PostAsync(outgoing + "/request", null), alice.PostAsync(outgoing + "/request", null));
        Assert.All(requests, result => Assert.Equal(HttpStatusCode.NoContent, result.StatusCode));
        Assert.Equal("outgoing", (await FriendAsync(alice)).GetProperty("status").GetString());
        Assert.Equal("incoming", (await FriendAsync(bob)).GetProperty("status").GetString());
        Assert.Equal("bob_social", (await FriendAsync(alice)).GetProperty("username").GetString());
        Assert.Equal("alice_social", (await FriendAsync(bob)).GetProperty("username").GetString());
        await alice.PostAsync(outgoing + "/accept", null).StatusAsync(HttpStatusCode.NotFound);
        await bob.PostAsync(incoming + "/request", null).StatusAsync(HttpStatusCode.Conflict);
        await stranger.DeleteAsync(outgoing).StatusAsync(HttpStatusCode.NotFound);
        await bob.PostAsync(incoming + "/accept", null).StatusAsync(HttpStatusCode.NoContent);
        await bob.PostAsync(incoming + "/accept", null).StatusAsync(HttpStatusCode.NoContent);

        await alice.PostAsync(Root + "/presence", null).StatusAsync(HttpStatusCode.NoContent);
        await bob.PostAsync(Root + "/presence", null).StatusAsync(HttpStatusCode.NoContent);
        await bob.PostAsync(Root + "/presence", null).StatusAsync(HttpStatusCode.NoContent);
        Assert.Equal("friend", (await FriendAsync(alice)).GetProperty("status").GetString());
        Assert.True((await FriendAsync(alice)).GetProperty("online").GetBoolean());
        Assert.Empty((await OverviewAsync(stranger)).GetProperty("friends").EnumerateArray());
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await using var update = sql.CreateCommand();
        update.CommandText = "UPDATE dbo.SocialPresence SET LastSeen = DATEADD(minute, -2, SYSDATETIMEOFFSET()) WHERE PlayerId = @player";
        update.Parameters.Add("@player", SqlDbType.NVarChar, 450).Value = bobId;
        Assert.Equal(1, await update.ExecuteNonQueryAsync());
        Assert.False((await FriendAsync(alice)).GetProperty("online").GetBoolean());

        await alice.PostAsync(outgoing + "/invite/ranked", null).StatusAsync(HttpStatusCode.BadRequest);
        foreach (var mode in new[] { "coop", "race", "competition" })
        {
            var id = await InviteAsync(alice, outgoing, mode);
            var path = Root + $"/invitations/{id}";
            await alice.PostAsync(outgoing + "/invite/" + mode, null).StatusAsync(HttpStatusCode.Conflict);
            await alice.PostAsync(path + "/accept", null).StatusAsync(HttpStatusCode.NotFound);
            await stranger.PostAsync(path + "/accept", null).StatusAsync(HttpStatusCode.NotFound);
            var responses = await Task.WhenAll(bob.PostAsync(path + "/accept", null), bob.PostAsync(path + "/accept", null));
            var room = await responses[0].JsonAsync();
            Assert.Equal(room.GetRawText(), (await responses[1].JsonAsync()).GetRawText());
            Assert.Equal(mode, room.GetProperty("mode").GetString());
            var roomId = room.GetProperty("roomId").GetGuid();
            var roomPath = mode == "race" ? $"/api/race/rooms/{roomId}" : $"/api/{mode}/{roomId}";
            var host = await (await alice.GetAsync(roomPath)).JsonAsync();
            var guest = await (await bob.GetAsync(roomPath)).JsonAsync();
            Assert.True(host.GetProperty("isHost").GetBoolean());
            Assert.False(guest.GetProperty("isHost").GetBoolean());
            Assert.True(host.GetProperty("guestJoined").GetBoolean());
            await stranger.GetAsync(roomPath).StatusAsync(HttpStatusCode.NotFound);
            Assert.False(Invitation(await OverviewAsync(alice), id).GetProperty("senderSeen").GetBoolean());
            var opened = await (await alice.PostAsync(path + "/open", null)).JsonAsync();
            Assert.Equal(roomId, opened.GetProperty("roomId").GetGuid());
            Assert.True(Invitation(await OverviewAsync(alice), id).GetProperty("senderSeen").GetBoolean());
        }

        var declined = await InviteAsync(alice, outgoing, "coop");
        await bob.DeleteAsync(Root + $"/invitations/{declined}").StatusAsync(HttpStatusCode.NoContent);
        await bob.PostAsync(Root + $"/invitations/{declined}/accept", null).StatusAsync(HttpStatusCode.Conflict);
        var cancelled = await InviteAsync(alice, outgoing, "race");
        await alice.DeleteAsync(Root + $"/invitations/{cancelled}").StatusAsync(HttpStatusCode.NoContent);
        var expired = await InviteAsync(alice, outgoing, "competition");
        update.CommandText = "UPDATE dbo.GameInvites SET ExpiresAt = DATEADD(second, -1, SYSDATETIMEOFFSET()) WHERE Id = @id";
        update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = expired;
        Assert.Equal(1, await update.ExecuteNonQueryAsync());
        await bob.PostAsync(Root + $"/invitations/{expired}/accept", null).StatusAsync(HttpStatusCode.Conflict);
        var pending = await InviteAsync(alice, outgoing, "competition");
        await bob.DeleteAsync(incoming).StatusAsync(HttpStatusCode.NoContent);
        await bob.PostAsync(Root + $"/invitations/{pending}/accept", null).StatusAsync(HttpStatusCode.Conflict);
        Assert.Empty((await OverviewAsync(alice)).GetProperty("friends").EnumerateArray());
        await alice.PostAsync(outgoing + "/invite/coop", null).StatusAsync(HttpStatusCode.NotFound);
    }

    private static async Task<string> FindAsync(HttpClient client, string username)
    {
        using var response = await client.GetAsync(Root + "/search?username=" + username);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var result = await response.JsonAsync();
        Assert.Equal(username.ToLowerInvariant(), result.GetProperty("username").GetString());
        return result.GetProperty("id").GetString()!;
    }

    private static async Task<JsonElement> OverviewAsync(HttpClient client) => await (await client.GetAsync(Root)).JsonAsync();

    private static async Task<JsonElement> FriendAsync(HttpClient client) =>
        Assert.Single((await OverviewAsync(client)).GetProperty("friends").EnumerateArray());

    private static async Task<Guid> InviteAsync(HttpClient client, string path, string mode) =>
        (await (await client.PostAsync(path + "/invite/" + mode, null)).JsonAsync()).GetProperty("id").GetGuid();

    private static JsonElement Invitation(JsonElement social, Guid id) =>
        Assert.Single(social.GetProperty("invitations").EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
}
