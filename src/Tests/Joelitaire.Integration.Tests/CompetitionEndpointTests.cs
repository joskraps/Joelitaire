using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class CompetitionEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [SqlServerFact]
    public async Task Scores_receipts_results_and_badges_remain_separate_from_coop()
    {
        using var host = fixture.CreatePlayerClient();
        using var guest = fixture.CreatePlayerClient();
        using var stranger = fixture.CreatePlayerClient();
        await host.RegisterAsync();
        await guest.RegisterAsync();
        await stranger.RegisterAsync();
        var room = await (await host.PostAsync("/api/competition", null)).JsonAsync();
        var id = room.GetProperty("id").GetGuid();
        var path = $"/api/competition/{id}";
        await host.GetAsync($"/api/coop/{id}").StatusAsync(HttpStatusCode.NotFound);
        await guest.PostAsync($"/api/coop/{id}/join", null).StatusAsync(HttpStatusCode.NotFound);
        await stranger.GetAsync(path).StatusAsync(HttpStatusCode.NotFound);
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await Action(host, path, "ready", 1).StatusAsync(HttpStatusCode.OK);
        await Action(guest, path, "ready", 1).StatusAsync(HttpStatusCode.OK);
        await Action(host, path, "start", 3).StatusAsync(HttpStatusCode.OK);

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
        var move = new {
            commandId = Guid.NewGuid(), action = "move", expectedVersion = 4,
            from = new { pile = "waste" }, to = new { pile = "foundation", index = (int)Suit.Clubs }, count = 1
        };
        await guest.PostAsJsonAsync(path + "/actions", move).StatusAsync(HttpStatusCode.BadRequest);
        var final = await (await host.PostAsJsonAsync(path + "/actions", move)).JsonAsync();
        var replay = await (await host.PostAsJsonAsync(path + "/actions", move)).JsonAsync();
        Assert.Equal(final.GetRawText(), replay.GetRawText());
        Assert.Equal("won", final.GetProperty("status").GetString());
        Assert.Equal(2010, final.GetProperty("yourScore").GetInt64());
        Assert.Equal(2000, final.GetProperty("opponentScore").GetInt64());
        var other = await (await guest.GetAsync(path)).JsonAsync();
        Assert.Equal("lost", other.GetProperty("status").GetString());
        foreach (var player in new[] { host, guest })
        {
            var history = await (await player.GetAsync("/api/profile/competition-history")).JsonAsync();
            Assert.Single(history.GetProperty("games").EnumerateArray());
            Assert.Empty((await (await player.GetAsync("/api/profile/coop-history")).JsonAsync()).GetProperty("games").EnumerateArray());
        }
        var profile = await (await host.GetAsync("/api/profile")).JsonAsync();
        Assert.Equal(1, profile.GetProperty("sharedBoardCompetition").GetProperty("wins").GetInt32());
        Assert.Equal(0, profile.GetProperty("privateCoop").GetProperty("wins").GetInt32());
        var badges = await Badges(host);
        Assert.Equal(id, badges["competition-first-win"].GetProperty("earnedGameId").GetGuid());
        Assert.Equal(id, badges["competition-finish"].GetProperty("earnedGameId").GetGuid());
        Assert.Equal(1, badges["competition-five-wins"].GetProperty("progress").GetInt32());
        Assert.Equal(0, badges["coop-first-win"].GetProperty("progress").GetInt32());
        Assert.Equal(0, (await Badges(guest))["competition-first-win"].GetProperty("progress").GetInt32());
        Assert.Empty((await (await stranger.GetAsync("/api/profile/competition-history")).JsonAsync()).GetProperty("games").EnumerateArray());
        update.CommandText = """
            INSERT dbo.CoopRooms (Id, HostId, GuestId, HostReady, GuestReady, HostTurn, HostConcedes,
                GuestConcedes, Status, Version, CompletedAt, Competitive, Winner, DecidedBy)
            SELECT NEWID(), HostId, GuestId, 1, 1, 0, 0, 0, 'finished', 10,
                DATEADD(second, n, CompletedAt), 1, 'host', CASE WHEN n = 5 THEN 'forfeit' ELSE 'passes' END
            FROM dbo.CoopRooms CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS extra(n)
            WHERE Id = @id;
            """;
        Assert.Equal(5, await update.ExecuteNonQueryAsync());
        var milestones = await Badges(host);
        Assert.Equal(5, milestones["competition-five-wins"].GetProperty("progress").GetInt32());
        Assert.Equal(JsonValueKind.String, milestones["competition-tactical"].GetProperty("earnedGameId").ValueKind);
        Assert.Equal(JsonValueKind.String, milestones["competition-five-wins"].GetProperty("earnedGameId").ValueKind);
    }

    private static async Task<Dictionary<string, JsonElement>> Badges(HttpClient player) =>
        (await (await player.GetAsync("/api/profile/achievements")).JsonAsync()).EnumerateArray()
            .ToDictionary(badge => badge.GetProperty("id").GetString()!);

    private static Task<HttpResponseMessage> Action(HttpClient player, string path, string action, int version) =>
        player.PostAsJsonAsync(path + "/actions", new { commandId = Guid.NewGuid(), action, expectedVersion = version });
}
