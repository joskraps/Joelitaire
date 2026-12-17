using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class AchievementEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Achievements = "/api/profile/achievements";

    [SqlServerFact]
    public async Task Private_awards_reconcile_history_and_process_a_retried_win_only_once()
    {
        using var player = fixture.CreatePlayerClient();
        using var other = fixture.CreatePlayerClient();
        await player.GetAsync(Achievements).StatusAsync(HttpStatusCode.Unauthorized);
        await player.RegisterAsync();
        await other.RegisterAsync();
        var game = await (await player.PostAsJsonAsync("/api/solo/", new { drawCount = 3, timerMinutes = 5 }))
            .JsonAsync(HttpStatusCode.Created);
        var gameId = game.GetProperty("id").GetGuid();

        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await InsertHistoryAsync(sql, gameId, 9, includeUndated: true);
        var response = await player.GetAsync(Achievements);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var history = await response.JsonAsync();
        Assert.Equal(JsonValueKind.Null, Badge(history, "first-win").GetProperty("earnedAt").ValueKind);
        Assert.Equal(9, Badge(history, "ten-wins").GetProperty("progress").GetInt32());
        Assert.Equal(0, Badge(history, "triple-draw").GetProperty("progress").GetInt32());

        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
        {
            var limit = suit == Suit.Clubs ? 12 : 13;
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, limit).Select(rank => new Card(suit, rank, true)));
        }
        board.Waste.Add(new(Suit.Clubs, 13, true));
        await using (var update = sql.CreateCommand())
        {
            update.CommandText = "UPDATE dbo.SoloGames SET State = JSON_MODIFY(State, '$.Board', JSON_QUERY(@board)) WHERE Id = @id;";
            update.Parameters.Add("@board", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(board.Snapshot());
            update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = gameId;
            Assert.Equal(1, await update.ExecuteNonQueryAsync());
        }

        var actions = $"/api/solo/{gameId}/actions";
        var finish = new
        {
            commandId = Guid.NewGuid(), expectedVersion = 0, action = "move",
            from = new { pile = "waste", index = (int?)null }, to = new { pile = "foundation", index = (int)Suit.Clubs }, count = 1
        };
        var result = await (await player.PostAsJsonAsync(actions, finish)).JsonAsync();
        var replay = await (await player.PostAsJsonAsync(actions, finish)).JsonAsync();
        Assert.Equal("won", result.GetProperty("outcome").GetString());
        Assert.Equal(result.GetRawText(), replay.GetRawText());
        await WaitForAwardsAsync(sql, gameId);
        var latest = await (await player.GetAsync(Achievements)).JsonAsync();
        foreach (var key in new[] { "triple-draw", "beat-the-clock", "ten-wins" })
            Assert.Equal(gameId, Badge(latest, key).GetProperty("earnedGameId").GetGuid());

        var isolated = await (await other.GetAsync(Achievements + $"?ownerId={gameId}")).JsonAsync();
        Assert.All(isolated.EnumerateArray(), item => Assert.Equal(0, item.GetProperty("progress").GetInt32()));

        await InsertHistoryAsync(sql, gameId, 40, includeUndated: false);
        var concurrent = await Task.WhenAll(player.GetAsync(Achievements), player.GetAsync(Achievements));
        var first = await concurrent[0].JsonAsync();
        var second = await concurrent[1].JsonAsync();
        Assert.Equal(Badge(first, "fifty-wins").GetProperty("earnedGameId").GetGuid(),
            Badge(second, "fifty-wins").GetProperty("earnedGameId").GetGuid());
        var allEarned = await (await player.GetAsync(Achievements)).JsonAsync();
        foreach (var key in new[] { "first-win", "triple-draw", "beat-the-clock", "ten-wins", "fifty-wins" })
            Assert.Equal(JsonValueKind.String, Badge(allEarned, key).GetProperty("earnedGameId").ValueKind);
        Assert.Equal(1, Badge(allEarned, "daily-clear").GetProperty("progress").GetInt32());
        Assert.Equal(0, Badge(allEarned, "weekly-clear").GetProperty("progress").GetInt32());
    }

    private static JsonElement Badge(JsonElement view, string id) =>
        Assert.Single(view.EnumerateArray(), badge => badge.GetProperty("id").GetString() == id);

    private static async Task InsertHistoryAsync(SqlConnection sql, Guid source, int count, bool includeUndated)
    {
        await using var insert = sql.CreateCommand();
        insert.CommandText = """
            WITH Wins AS (
                SELECT TOP (@count) ROW_NUMBER() OVER (ORDER BY object_id) AS Number
                FROM sys.all_objects
            )
            INSERT INTO dbo.SoloGames (Id, OwnerId, Outcome, State, Version, DrawCount, TimedOut,
                IsDaily, StartedBeforeScoringCutover, CompletedAt)
            SELECT NEWID(), source.OwnerId, 'won', source.State, 1, 1, 0, 0, 0,
                CASE WHEN @undated = 1 AND Wins.Number = 1 THEN NULL
                ELSE DATEADD(second, CAST(Wins.Number AS int), CAST('2026-01-01' AS datetimeoffset)) END
            FROM dbo.SoloGames AS source CROSS JOIN Wins WHERE source.Id = @id;
            """;
        insert.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = source;
        insert.Parameters.Add("@count", SqlDbType.Int).Value = count;
        insert.Parameters.Add("@undated", SqlDbType.Bit).Value = includeUndated;
        Assert.Equal(count, await insert.ExecuteNonQueryAsync());
        if (includeUndated)
        {
            insert.CommandText = """
                INSERT INTO dbo.SoloGames (Id, OwnerId, Outcome, State, Version, DrawCount, TimedOut,
                    IsDaily, StartedBeforeScoringCutover, RankedPeriodStart, TimerMinutes)
                SELECT NEWID(), source.OwnerId, 'won', source.State, 1, 3, 0, 1, 0, SYSDATETIMEOFFSET(), 10
                FROM dbo.SoloGames AS source WHERE source.Id = @id
                UNION ALL
                SELECT NEWID(), source.OwnerId, 'lost', source.State, 1, 3, 1, 0, 0, NULL, 5
                FROM dbo.SoloGames AS source WHERE source.Id = @id;
                """;
            Assert.Equal(2, await insert.ExecuteNonQueryAsync());
        }
    }

    private static async Task WaitForAwardsAsync(SqlConnection sql, Guid gameId)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var query = sql.CreateCommand();
        query.CommandText = "SELECT COUNT(*) FROM dbo.SoloBadgeAwards WHERE GameId = @id;";
        query.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = gameId;
        while ((int)(await query.ExecuteScalarAsync(timeout.Token))! != 3)
            await Task.Delay(100, timeout.Token);
    }
}
