using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class SoloEndpointTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Move_receipts_are_idempotent_and_results_are_owned_by_the_player()
    {
        using var player = fixture.CreatePlayerClient();
        using var other = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        await other.RegisterAsync();

        await player.PostAsJsonAsync("/api/solo/", new { drawCount = 2 }).StatusAsync(HttpStatusCode.BadRequest);
        var game = await (await player.PostAsJsonAsync("/api/solo/", new { drawCount = 3, timerMinutes = 10 }))
            .JsonAsync(HttpStatusCode.Created);
        var gameUrl = "/api/solo/" + game.GetProperty("id").GetGuid();
        var actions = gameUrl + "/actions";
        await other.GetAsync(gameUrl).StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync(gameUrl).StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "undo" })
            .StatusAsync(HttpStatusCode.BadRequest);

        var commandId = Guid.NewGuid();
        var draw = new { commandId, expectedVersion = 0, action = "draw" };
        await other.PostAsJsonAsync(actions, draw).StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.Empty, expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var after = await (await player.PostAsJsonAsync(actions, draw)).JsonAsync();
        var retry = await (await player.PostAsJsonAsync(actions, draw)).JsonAsync();
        Assert.Equal(21, after.GetProperty("stockCount").GetInt32());
        Assert.Equal(after.GetRawText(), retry.GetRawText());
        await player.PostAsJsonAsync(actions, new { commandId, expectedVersion = 0, action = "undo" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.Conflict);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 1, action = "invalid" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var undone = await (await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 1, action = "undo" })).JsonAsync();
        Assert.Equal(24, undone.GetProperty("stockCount").GetInt32());
        var ended = await (await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 2, action = "concede" })).JsonAsync();
        Assert.Equal("lost", ended.GetProperty("outcome").GetString());
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 3, action = "draw" })
            .StatusAsync(HttpStatusCode.BadRequest);

        await player.GetAsync("/api/profile").StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/top-scores").StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/solo-history").StatusAsync(HttpStatusCode.OK);
        await other.GetAsync("/api/profile/solo-history?page=0").StatusAsync(HttpStatusCode.BadRequest);
    }

    [SqlServerFact]
    public async Task Daily_and_weekly_resume_the_same_active_run_and_keep_results_in_their_own_ladders()
    {
        using var player = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        var daily = "/api/solo/daily/";
        var weekly = "/api/solo/weekly/";
        await player.GetAsync(daily).StatusAsync(HttpStatusCode.OK);
        await player.GetAsync(weekly).StatusAsync(HttpStatusCode.OK);
        var start = await (await player.PostAsJsonAsync(daily, new { })).JsonAsync();
        var id = start.GetProperty("gameId").GetGuid();
        var existing = await (await player.PostAsJsonAsync(weekly, new { })).JsonAsync();
        Assert.Equal(id, existing.GetProperty("gameId").GetGuid());
        await player.GetAsync(daily + id).StatusAsync(HttpStatusCode.OK);
        await player.GetAsync(weekly + id).StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync(daily + id + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(daily + "practice", new { }).StatusAsync(HttpStatusCode.Conflict);
        for (var attempt = 2; attempt <= 3; attempt++)
        {
            var retry = await (await player.PostAsJsonAsync(daily, new { })).JsonAsync();
            var retryId = retry.GetProperty("gameId").GetGuid();
            var board = await (await player.GetAsync(daily + retryId)).JsonAsync();
            Assert.Equal(attempt, board.GetProperty("dailyAttempt").GetInt32());
            await player.PostAsJsonAsync(daily + "practice", new { }).StatusAsync(HttpStatusCode.Conflict);
            await player.PostAsJsonAsync(daily + retryId + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
                .StatusAsync(HttpStatusCode.OK);
        }
        await player.PostAsJsonAsync(daily, new { }).StatusAsync(HttpStatusCode.Conflict);
        var practice = await (await player.PostAsJsonAsync(daily + "practice", new { })).JsonAsync();
        var practiceId = practice.GetProperty("gameId").GetGuid();
        var practiceBoard = await (await player.GetAsync(daily + practiceId)).JsonAsync();
        Assert.True(practiceBoard.GetProperty("dailyPractice").GetBoolean());
        await player.GetAsync("/api/solo/" + practiceId).StatusAsync(HttpStatusCode.NotFound);
        Assert.Equal(practiceId, (await (await player.PostAsJsonAsync(daily + "practice", new { })).JsonAsync()).GetProperty("gameId").GetGuid());
        await player.PostAsJsonAsync(daily + practiceId + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        var rankedHistory = await (await player.GetAsync("/api/profile/daily-solo")).JsonAsync();
        Assert.Equal(3, rankedHistory.GetProperty("games").GetArrayLength());
        Assert.NotEqual(practiceId, (await (await player.PostAsJsonAsync(daily + "practice", new { })).JsonAsync()).GetProperty("gameId").GetGuid());
        await player.GetAsync("/api/profile/daily-solo").StatusAsync(HttpStatusCode.OK);

        var weeklyStart = await (await player.PostAsJsonAsync(weekly, new { })).JsonAsync();
        var weeklyId = weeklyStart.GetProperty("gameId").GetGuid();
        Assert.NotEqual(id, weeklyId);
        await player.GetAsync(weekly + weeklyId).StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(weekly + weeklyId + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/weekly-solo").StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Daily_solves_persist_the_attempt_multiplier_and_lock_ranked_play()
    {
        const string daily = "/api/solo/daily/";
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
        {
            var limit = suit == Suit.Clubs ? 12 : 13;
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, limit).Select(rank => new Card(suit, rank, true)));
        }
        board.Waste.Add(new(Suit.Clubs, 13, true));
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            using var player = fixture.CreatePlayerClient();
            await player.RegisterAsync();
            for (var previous = 1; previous < attempt; previous++)
            {
                var lost = await (await player.PostAsJsonAsync(daily, new { })).JsonAsync();
                var lostId = lost.GetProperty("gameId").GetGuid();
                await player.PostAsJsonAsync(daily + lostId + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
                    .StatusAsync(HttpStatusCode.OK);
            }
            var started = await (await player.PostAsJsonAsync(daily, new { })).JsonAsync();
            var id = started.GetProperty("gameId").GetGuid();
            await using (var update = sql.CreateCommand())
            {
                update.CommandText = "UPDATE dbo.SoloGames SET State = JSON_MODIFY(State, '$.Board', JSON_QUERY(@board)) WHERE Id = @id;";
                update.Parameters.Add("@board", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(board.Snapshot());
                update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
                Assert.Equal(1, await update.ExecuteNonQueryAsync());
            }
            var finish = new
            {
                commandId = Guid.NewGuid(), expectedVersion = 0, action = "move",
                from = new { pile = "waste", index = (int?)null }, to = new { pile = "foundation", index = (int)Suit.Clubs }, count = 1
            };
            var url = daily + id + "/actions";
            var won = await (await player.PostAsJsonAsync(url, finish)).JsonAsync();
            var remaining = won.GetProperty("deadline").GetDateTimeOffset() - won.GetProperty("serverTime").GetDateTimeOffset();
            var baseScore = 2010 + (long)Math.Floor(remaining.TotalSeconds / 10);
            var expected = baseScore * new[] { 100, 85, 70 }[attempt - 1] / 100;
            Assert.Equal("won", won.GetProperty("outcome").GetString());
            Assert.Equal(expected, won.GetProperty("score").GetInt64());
            Assert.Equal(won.GetRawText(), (await (await player.PostAsJsonAsync(url, finish)).JsonAsync()).GetRawText());
            Assert.Equal(expected, (await (await player.GetAsync(daily + id)).JsonAsync()).GetProperty("score").GetInt64());
            var overview = await (await player.GetAsync(daily)).JsonAsync();
            Assert.True(overview.GetProperty("solved").GetBoolean());
            Assert.Equal(0, overview.GetProperty("attemptsRemaining").GetInt32());
            var own = Assert.Single(overview.GetProperty("standings").EnumerateArray(), row => row.GetProperty("isYou").GetBoolean());
            Assert.Equal(expected, own.GetProperty("score").GetInt64());
            Assert.Equal(attempt, own.GetProperty("solveAttempt").GetInt32());
            await player.PostAsJsonAsync(daily, new { }).StatusAsync(HttpStatusCode.Conflict);
            await player.PostAsJsonAsync(daily + "practice", new { }).StatusAsync(HttpStatusCode.OK);
        }
    }
}
