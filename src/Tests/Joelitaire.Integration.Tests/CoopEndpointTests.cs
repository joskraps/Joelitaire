using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class CoopEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [SqlServerFact]
    public async Task Shared_turns_receipts_reconnect_and_separate_results_are_account_scoped()
    {
        using var host = fixture.CreatePlayerClient();
        using var guest = fixture.CreatePlayerClient();
        using var stranger = fixture.CreatePlayerClient();
        await host.GetAsync("/api/coop").StatusAsync(HttpStatusCode.Unauthorized);
        await host.RegisterAsync();
        await guest.RegisterAsync();
        await stranger.RegisterAsync();

        var room = await (await host.PostAsync("/api/coop", null)).JsonAsync();
        var id = room.GetProperty("id").GetGuid();
        var path = $"/api/coop/{id}";
        await stranger.GetAsync(path).StatusAsync(HttpStatusCode.NotFound);
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await stranger.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.Conflict);
        await Action(host, path, 1, "start").StatusAsync(HttpStatusCode.BadRequest);
        var ready = await Task.WhenAll(Action(host, path, 1, "ready"), Action(guest, path, 1, "ready"));
        Assert.All(ready, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        await Action(guest, path, 3, "start").StatusAsync(HttpStatusCode.BadRequest);
        await Action(host, path, 3, "start").StatusAsync(HttpStatusCode.OK);

        var before = await (await host.GetAsync(path)).JsonAsync();
        Assert.True(before.GetProperty("yourTurn").GetBoolean());
        Assert.Equal(24, before.GetProperty("game").GetProperty("stockCount").GetInt32());
        await Action(guest, path, 4, "draw").StatusAsync(HttpStatusCode.BadRequest);
        var draw = new { commandId = Guid.NewGuid(), expectedVersion = 4, action = "draw" };
        var played = await (await host.PostAsJsonAsync(path + "/actions", draw)).JsonAsync();
        Assert.False(played.GetProperty("yourTurn").GetBoolean());
        var replay = await (await host.PostAsJsonAsync(path + "/actions", draw)).JsonAsync();
        Assert.Equal(played.GetRawText(), replay.GetRawText());
        await host.PostAsJsonAsync(path + "/actions", draw with { action = "pass" }).StatusAsync(HttpStatusCode.BadRequest);
        await Action(guest, path, 4, "pass").StatusAsync(HttpStatusCode.Conflict);
        var partner = await (await guest.PostAsync(path + "/presence", null)).JsonAsync();
        Assert.True(partner.GetProperty("yourTurn").GetBoolean());
        Assert.Equal(23, partner.GetProperty("game").GetProperty("stockCount").GetInt32());

        await Action(guest, path, 5, "pass").StatusAsync(HttpStatusCode.OK);
        await Action(host, path, 6, "concede").StatusAsync(HttpStatusCode.OK);
        await Action(host, path, 7, "withdraw").StatusAsync(HttpStatusCode.OK);
        await Action(guest, path, 8, "concede").StatusAsync(HttpStatusCode.OK);

        // A persisted one-move board proves the normal action route records a shared win.
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, suit == Suit.Clubs ? 12 : 13).Select(rank => new Card(suit, rank, true)));
        board.Waste.Add(new(Suit.Clubs, 13, true));
        await using var update = sql.CreateCommand();
        update.CommandText = "UPDATE dbo.CoopRooms SET BoardState = @board WHERE Id = @id";
        update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        update.Parameters.Add("@board", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(board.Snapshot());
        Assert.Equal(1, await update.ExecuteNonQueryAsync());
        var completed = await (await host.PostAsJsonAsync(path + "/actions", new {
            commandId = Guid.NewGuid(), expectedVersion = 9, action = "move",
            from = new { pile = "waste" }, to = new { pile = "foundation", index = (int)Suit.Clubs }, count = 1
        })).JsonAsync();
        Assert.Equal("won", completed.GetProperty("status").GetString());
        foreach (var player in new[] { host, guest })
        {
            var profile = await (await player.GetAsync("/api/profile")).JsonAsync();
            Assert.Equal(1, profile.GetProperty("privateCoop").GetProperty("wins").GetInt32());
            Assert.Equal(0, profile.GetProperty("solo").GetProperty("wins").GetInt32());
            var history = await (await player.GetAsync("/api/profile/coop-history")).JsonAsync();
            Assert.Single(history.GetProperty("games").EnumerateArray());
            var badges = (await (await player.GetAsync("/api/profile/achievements")).JsonAsync()).EnumerateArray()
                .ToDictionary(item => item.GetProperty("id").GetString()!);
            Assert.Equal(id, badges["coop-first-win"].GetProperty("earnedGameId").GetGuid());
            Assert.Equal(1, badges["coop-five-wins"].GetProperty("progress").GetInt32());
            Assert.Equal(1, badges["coop-three-partners"].GetProperty("progress").GetInt32());
            Assert.Equal(1, badges["coop-repeat-partner"].GetProperty("progress").GetInt32());
            Assert.Equal(JsonValueKind.Null, badges["coop-repeat-partner"].GetProperty("earnedGameId").ValueKind);
        }
        Assert.Empty((await (await stranger.GetAsync("/api/profile/coop-history")).JsonAsync()).GetProperty("games").EnumerateArray());
        var strangerBadges = (await (await stranger.GetAsync("/api/profile/achievements")).JsonAsync()).EnumerateArray();
        Assert.All(strangerBadges.Where(item => item.GetProperty("id").GetString()!.StartsWith("coop-", StringComparison.Ordinal)),
            item => Assert.Equal(0, item.GetProperty("progress").GetInt32()));
        Assert.Empty((await (await host.GetAsync("/api/coop")).JsonAsync()).EnumerateArray());

        var next = await (await host.PostAsync("/api/coop", null)).JsonAsync();
        var nextPath = $"/api/coop/{next.GetProperty("id").GetGuid()}";
        await guest.PostAsync(nextPath + "/join", null).StatusAsync(HttpStatusCode.OK);
        await Action(host, nextPath, 1, "ready").StatusAsync(HttpStatusCode.OK);
        await Action(guest, nextPath, 2, "ready").StatusAsync(HttpStatusCode.OK);
        await Action(host, nextPath, 3, "start").StatusAsync(HttpStatusCode.OK);
        var concessions = await Task.WhenAll(Action(host, nextPath, 4, "concede"), Action(guest, nextPath, 4, "concede"));
        Assert.All(concessions, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var settled = await (await host.GetAsync(nextPath)).JsonAsync();
        Assert.Equal("lost", settled.GetProperty("status").GetString());
        var totals = (await (await host.GetAsync("/api/profile")).JsonAsync()).GetProperty("privateCoop");
        Assert.Equal(1, totals.GetProperty("losses").GetInt32());
        Assert.Equal(.5, totals.GetProperty("winRate").GetDouble());

        update.CommandText = """
            INSERT dbo.CoopRooms (Id, HostId, GuestId, HostReady, GuestReady, HostTurn,
                HostConcedes, GuestConcedes, CompletedAt, Status, Version)
            SELECT NEWID(), CASE WHEN n = 1 THEN GuestId ELSE HostId END,
                CASE WHEN n = 1 THEN HostId WHEN n = 2 THEN 'partner-two'
                     WHEN n = 3 THEN 'partner-three' ELSE GuestId END,
                1, 1, 0, 0, 0, DATEADD(second, n, CompletedAt), 'won', 10
            FROM dbo.CoopRooms CROSS JOIN (VALUES (1), (2), (3), (4)) AS extra(n)
            WHERE Id = @id;
            """;
        Assert.Equal(4, await update.ExecuteNonQueryAsync());
        var milestones = (await (await host.GetAsync("/api/profile/achievements")).JsonAsync()).EnumerateArray()
            .Where(item => item.GetProperty("id").GetString()!.StartsWith("coop-", StringComparison.Ordinal)).ToArray();
        Assert.Equal(4, milestones.Length);
        Assert.All(milestones, item =>
        {
            Assert.Equal(JsonValueKind.String, item.GetProperty("earnedGameId").ValueKind);
            Assert.Equal(item.GetProperty("goal").GetInt32(), item.GetProperty("progress").GetInt32());
        });
    }

    private static Task<HttpResponseMessage> Action(HttpClient player, string path, int version, string action) =>
        player.PostAsJsonAsync(path + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = version, action });

    [SqlServerFact]
    public async Task Worker_passes_a_missing_turn_and_abandons_an_expired_seat()
    {
        using var host = fixture.CreatePlayerClient();
        using var guest = fixture.CreatePlayerClient();
        await host.RegisterAsync();
        await guest.RegisterAsync();
        var room = await (await host.PostAsync("/api/coop", null)).JsonAsync();
        var id = room.GetProperty("id").GetGuid();
        var path = $"/api/coop/{id}";
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await Action(host, path, 1, "ready").StatusAsync(HttpStatusCode.OK);
        await Action(guest, path, 2, "ready").StatusAsync(HttpStatusCode.OK);
        await Action(host, path, 3, "start").StatusAsync(HttpStatusCode.OK);

        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await using var update = sql.CreateCommand();
        update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        update.CommandText = """
            UPDATE dbo.CoopRooms SET HostContact = DATEADD(second, -20, SYSDATETIMEOFFSET()),
                TurnStartedAt = DATEADD(second, -20, SYSDATETIMEOFFSET()),
                NextCheckAt = DATEADD(second, -1, SYSDATETIMEOFFSET()) WHERE Id = @id
            """;
        await update.ExecuteNonQueryAsync();
        await WaitForRoomAsync(guest, path, view => view.GetProperty("yourTurn").GetBoolean());
        var reconnect = await (await host.PostAsync(path + "/presence", null)).JsonAsync();
        Assert.Equal("playing", reconnect.GetProperty("status").GetString());
        Assert.False(reconnect.GetProperty("yourTurn").GetBoolean());
        await Action(guest, path, reconnect.GetProperty("version").GetInt32(), "pass").StatusAsync(HttpStatusCode.OK);

        update.CommandText = """
            UPDATE dbo.CoopRooms SET GuestContact = DATEADD(second, -76, SYSDATETIMEOFFSET()),
                NextCheckAt = DATEADD(second, -1, SYSDATETIMEOFFSET()) WHERE Id = @id
            """;
        await update.ExecuteNonQueryAsync();
        await WaitForRoomAsync(host, path, view => view.GetProperty("status").GetString() == "abandoned");
        foreach (var player in new[] { host, guest })
        {
            var totals = (await (await player.GetAsync("/api/profile")).JsonAsync()).GetProperty("privateCoop");
            Assert.Equal(1, totals.GetProperty("abandoned").GetInt32());
            Assert.Equal(0, totals.GetProperty("losses").GetInt32());
            Assert.Equal(JsonValueKind.Null, totals.GetProperty("winRate").ValueKind);
        }
    }

    private static async Task WaitForRoomAsync(HttpClient player, string path, Func<JsonElement, bool> settled)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!settled(await (await player.GetAsync(path, timeout.Token)).JsonAsync()))
            await Task.Delay(100, timeout.Token);
    }
}
