using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class RaceEndpointTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Player_exhibition_runs_a_private_race_and_publishes_lobby_updates()
    {
        using var host = fixture.CreatePlayerClient();
        using var guest = fixture.CreatePlayerClient();
        using var outsider = fixture.CreatePlayerClient();
        await host.RegisterAsync();
        await guest.RegisterAsync();
        await outsider.RegisterAsync();
        var created = await (await host.PostAsJsonAsync("/api/race/rooms/", new { })).JsonAsync(HttpStatusCode.Created);
        var path = "/api/race/rooms/" + created.GetProperty("id").GetGuid();
        await outsider.GetAsync(path).StatusAsync(HttpStatusCode.NotFound);
        await host.GetAsync(path).StatusAsync(HttpStatusCode.OK);
        await guest.GetAsync(path + "/connection").StatusAsync(HttpStatusCode.NotFound);
        await host.GetAsync(path + "/connection").StatusAsync(HttpStatusCode.NoContent);
        await host.PostAsync(path + "/connection?milliseconds=-1", null).StatusAsync(HttpStatusCode.BadRequest);

        using var streamTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        using var stream = await host.GetAsync("/api/realtime/events", HttpCompletionOption.ResponseHeadersRead, streamTimeout.Token);
        Assert.Equal(HttpStatusCode.OK, stream.StatusCode);
        using var reader = new StreamReader(await stream.Content.ReadAsStreamAsync(streamTimeout.Token));
        await ReadEventAsync(reader, "connected", streamTimeout.Token);
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await outsider.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.Conflict);
        await ReadEventAsync(reader, "race.lobby", streamTimeout.Token);
        await guest.PostAsync(path + "/connection?milliseconds=123", null).StatusAsync(HttpStatusCode.OK);
        await ReadEventAsync(reader, "race.connection", streamTimeout.Token);

        var settings = new { drawCount = 3, countdownMinutes = 3 };
        await guest.PutAsJsonAsync(path + "/settings", settings).StatusAsync(HttpStatusCode.Forbidden);
        await host.PutAsJsonAsync(path + "/settings", new { drawCount = 2 }).StatusAsync(HttpStatusCode.BadRequest);
        await host.PutAsJsonAsync(path + "/settings", settings).StatusAsync(HttpStatusCode.OK);
        await host.PutAsync(path + "/ready?ready=true", null).StatusAsync(HttpStatusCode.OK);
        await guest.PutAsync(path + "/ready?ready=true", null).StatusAsync(HttpStatusCode.OK);
        await host.PutAsJsonAsync(path + "/settings", settings).StatusAsync(HttpStatusCode.Conflict);
        var match = path + "/match";
        var game = await WaitForBoardAsync(host, match);
        Assert.Equal(3, game.GetProperty("drawCount").GetInt32());
        await outsider.GetAsync(match).StatusAsync(HttpStatusCode.NotFound);
        await host.PostAsJsonAsync(match + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        await outsider.PostAsJsonAsync(match + "/presence", new { }).StatusAsync(HttpStatusCode.NotFound);
        await outsider.PostAsJsonAsync(match + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.NotFound);
        await host.PostAsJsonAsync(match + "/actions", new { commandId = Guid.Empty, expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await host.PostAsJsonAsync(match + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 77, action = "draw" })
            .StatusAsync(HttpStatusCode.Conflict);
        await ConcedeAsync(host, match);
        await ConcedeAsync(guest, match);
        var settled = await (await host.GetAsync(match)).JsonAsync();
        Assert.Equal("draw", settled.GetProperty("winner").GetString());
        await host.GetAsync("/api/profile/player-races").StatusAsync(HttpStatusCode.OK);
        await host.GetAsync("/api/profile/player-races/fastest").StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Ranked_queue_validates_ready_offers_and_settles_shared_standings()
    {
        using var first = fixture.CreatePlayerClient();
        using var second = fixture.CreatePlayerClient();
        await first.RegisterAsync();
        await second.RegisterAsync();
        const string queue = "/api/race/ranked/queue";
        await first.PostAsJsonAsync(queue, new { action = "accept" }).StatusAsync(HttpStatusCode.BadRequest);
        var idle = await (await first.GetAsync(queue)).JsonAsync();
        Assert.Equal("idle", idle.GetProperty("status").GetString());
        var waiting = await (await first.PostAsJsonAsync(queue, new { action = "join" })).JsonAsync();
        Assert.Equal("waiting", waiting.GetProperty("status").GetString());
        var left = await (await first.PostAsJsonAsync(queue, new { action = "leave" })).JsonAsync();
        Assert.Equal("idle", left.GetProperty("status").GetString());
        await first.PostAsJsonAsync(queue, new { action = "join" }).StatusAsync(HttpStatusCode.OK);
        var ready = await (await second.PostAsJsonAsync(queue, new { action = "join" })).JsonAsync();
        var offerId = ready.GetProperty("offerId").GetGuid();
        var accepted = await (await first.PostAsJsonAsync(queue, new { action = "accept", offerId })).JsonAsync();
        Assert.True(accepted.GetProperty("accepted").GetBoolean());
        var paired = await (await second.PostAsJsonAsync(queue, new { action = "accept", offerId })).JsonAsync();
        var match = "/api/race/ranked/" + paired.GetProperty("matchId").GetGuid() + "/match";

        await first.PostAsJsonAsync(match + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        var waitingForScreen = await (await first.GetAsync(match)).JsonAsync();
        Assert.Equal(JsonValueKind.Null, waitingForScreen.GetProperty("startsAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, waitingForScreen.GetProperty("game").ValueKind);
        await first.PostAsJsonAsync(match + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.Conflict);
        await second.PostAsJsonAsync(match + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        await WaitForBoardAsync(first, match);
        var revealed = await (await second.GetAsync(match)).JsonAsync();
        var start = revealed.GetProperty("startsAt").GetDateTimeOffset();
        Assert.Equal(start, revealed.GetProperty("clockStartedAt").GetDateTimeOffset());
        Assert.Equal(start.AddMinutes(10), revealed.GetProperty("deadline").GetDateTimeOffset());
        await ConcedeAsync(first, match);
        await ConcedeAsync(second, match);
        var standings = await (await first.GetAsync("/api/race/ranked/standings")).JsonAsync();
        var own = Assert.Single(standings.GetProperty("standings").EnumerateArray(), entry => entry.GetProperty("isYou").GetBoolean());
        Assert.Equal(1, own.GetProperty("points").GetInt32());
        Assert.Equal(1, own.GetProperty("draws").GetInt32());
        await first.GetAsync("/api/race/ranked/standings?page=0").StatusAsync(HttpStatusCode.BadRequest);
        await first.GetAsync("/api/profile/ranked-races").StatusAsync(HttpStatusCode.OK);

        await first.PostAsJsonAsync(queue, new { action = "join" }).StatusAsync(HttpStatusCode.OK);
        var rematch = await (await second.PostAsJsonAsync(queue, new { action = "join" })).JsonAsync();
        var rematchOffer = rematch.GetProperty("offerId").GetGuid();
        await first.PostAsJsonAsync(queue, new { action = "accept", offerId = rematchOffer }).StatusAsync(HttpStatusCode.OK);
        var rematchQueue = await (await second.PostAsJsonAsync(queue, new { action = "accept", offerId = rematchOffer })).JsonAsync();
        var corruptedId = rematchQueue.GetProperty("matchId").GetGuid();
        await using (var sql = new SqlConnection(fixture.ConnectionString))
        {
            await sql.OpenAsync();
            using var command = sql.CreateCommand();
            command.CommandText = "UPDATE dbo.RaceRooms SET MatchState = N'{', NextUpdateAt = NULL WHERE Id = @id;";
            command.Parameters.Add("@id", System.Data.SqlDbType.UniqueIdentifier).Value = corruptedId;
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }

        var corruptMatch = "/api/race/ranked/" + corruptedId + "/match";
        await first.PostAsJsonAsync(corruptMatch + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        var voided = await (await second.GetAsync(corruptMatch)).JsonAsync();
        Assert.Equal("void", voided.GetProperty("winner").GetString());
        var history = await (await second.GetAsync("/api/profile/ranked-races")).JsonAsync();
        var voidResult = Assert.Single(history.GetProperty("games").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == corruptedId);
        Assert.Equal("void", voidResult.GetProperty("result").GetString());
        var afterVoid = await (await first.GetAsync("/api/race/ranked/standings")).JsonAsync();
        Assert.Equal(1, Assert.Single(afterVoid.GetProperty("standings").EnumerateArray(),
            item => item.GetProperty("isYou").GetBoolean()).GetProperty("points").GetInt32());
    }

    [SqlServerFact]
    public async Task Bot_exhibition_exposes_its_start_state_and_replays_an_accepted_move()
    {
        using var client = fixture.CreatePlayerClient();
        await client.RegisterAsync();
        await client.PostAsJsonAsync("/api/race/bot/", new { drawCount = 1, difficulty = "unsupported" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var start = await (await client.PostAsJsonAsync("/api/race/bot/", new { drawCount = 1, difficulty = "relaxed", countdownMinutes = 1 }))
            .JsonAsync(HttpStatusCode.Created);
        await client.GetAsync("/api/race/bot/" + Guid.NewGuid()).StatusAsync(HttpStatusCode.NotFound);
        var id = start.GetProperty("id").GetGuid();
        var active = await (await client.GetAsync("/api/race/bot/active")).JsonAsync();
        Assert.Equal(id, active.GetProperty("id").GetGuid());
        var match = "/api/race/bot/" + id;
        var board = await WaitForBoardAsync(client, match);
        var move = new { commandId = Guid.NewGuid(), expectedVersion = board.GetProperty("version").GetInt32(), action = "draw" };
        await client.PostAsJsonAsync(match + "/actions", move with { commandId = Guid.NewGuid(), action = "undo" })
            .StatusAsync(HttpStatusCode.Conflict);
        await client.PostAsJsonAsync(match + "/actions", move with { commandId = Guid.Empty }).StatusAsync(HttpStatusCode.BadRequest);
        await client.PostAsJsonAsync("/api/race/bot/" + Guid.NewGuid() + "/actions", move).StatusAsync(HttpStatusCode.NotFound);
        var applied = await (await client.PostAsJsonAsync(match + "/actions", move)).JsonAsync();
        await client.PostAsJsonAsync(match + "/actions", move with { action = "undo" }).StatusAsync(HttpStatusCode.BadRequest);
        var replay = await (await client.PostAsJsonAsync(match + "/actions", move)).JsonAsync();
        Assert.Equal(23, applied.GetProperty("game").GetProperty("stockCount").GetInt32());
        Assert.Equal(applied.GetRawText(), replay.GetRawText());
        var undone = await (await client.PostAsJsonAsync(match + "/actions",
            new { commandId = Guid.NewGuid(), expectedVersion = 1, action = "undo" })).JsonAsync();
        Assert.Equal(24, undone.GetProperty("game").GetProperty("stockCount").GetInt32());
        await client.GetAsync("/api/profile/bot-races?page=0").StatusAsync(HttpStatusCode.BadRequest);
        await client.GetAsync("/api/profile/bot-races").StatusAsync(HttpStatusCode.OK);
        await client.GetAsync("/api/profile/bot-races/fastest").StatusAsync(HttpStatusCode.OK);
    }

    private static async Task<JsonElement> WaitForBoardAsync(HttpClient client, string match)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var state = await (await client.GetAsync(match, timeout.Token)).JsonAsync();
            var board = state.GetProperty("game");
            if (board.ValueKind == JsonValueKind.Object)
                return board;
            await Task.Delay(100, timeout.Token);
        }
    }

    private static Task ConcedeAsync(HttpClient client, string match) =>
        client.PostAsJsonAsync(match + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);

    private static async Task ReadEventAsync(StreamReader reader, string eventName, CancellationToken cancellation)
    {
        while (await reader.ReadLineAsync(cancellation) is { } line)
            if (line == $"event: {eventName}") return;
        Assert.Fail($"The stream disconnected before the {eventName} event.");
    }
}
