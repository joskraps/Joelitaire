using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class SoloChallengeEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Challenges = "/api/solo/challenges";

    [SqlServerFact]
    public async Task Players_share_a_daily_deal_but_attempts_and_badges_are_private()
    {
        using var player = fixture.CreatePlayerClient();
        using var other = fixture.CreatePlayerClient();
        await player.GetAsync(Challenges).StatusAsync(HttpStatusCode.Unauthorized);
        await player.RegisterAsync();
        await other.RegisterAsync();

        var today = await (await player.GetAsync(Challenges)).JsonAsync();
        var day = today.GetProperty("day").GetDateTimeOffset();
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await using var seed = sql.CreateCommand();
        // Assign a known legal move from nineteen to twenty foundation cards.
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
        {
            var count = suit == Suit.Clubs ? 4 : 5;
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, count).Select(rank => new Card(suit, rank, true)));
        }
        board.Tableau[0].Add(new(Suit.Clubs, 5, true));
        board.Stock.Add(new(Suit.Clubs, 6));
        seed.Parameters.Add("@day", SqlDbType.DateTimeOffset).Value = day;
        seed.Parameters.Add("@board", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(board.Snapshot());

        var concurrent = await Task.WhenAll(player.PostAsync(Challenges, null), player.PostAsync(Challenges, null));
        var first = await GameIdAsync(concurrent[0]);
        Assert.Equal(first, await GameIdAsync(concurrent[1]));
        var otherId = await GameIdAsync(await other.PostAsync(Challenges, null));
        Assert.NotEqual(first, otherId);

        var path = $"{Challenges}/{first}";
        await other.GetAsync(path).StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync($"/api/solo/{first}").StatusAsync(HttpStatusCode.NotFound);
        var current = await (await player.GetAsync(path)).JsonAsync();
        var otherBoard = await (await other.GetAsync($"{Challenges}/{otherId}")).JsonAsync();
        Assert.Equal(current.GetProperty("tableau").GetRawText(), otherBoard.GetProperty("tableau").GetRawText());
        Assert.False(current.TryGetProperty("stock", out _));
        Assert.Equal(0, current.GetProperty("challenge").GetProperty("progress").GetInt32());

        seed.CommandText = """
            UPDATE dbo.SoloChallengeDeals SET Kind = 0, Board = @board WHERE Day = @day;
            UPDATE dbo.SoloGames SET ChallengeKind = 0, DrawCount = 1,
                State = JSON_MODIFY(State, '$.Board', JSON_QUERY(@board)) WHERE ChallengeDay = @day;
            """;
        Assert.Equal(3, await seed.ExecuteNonQueryAsync());

        var move = new
        {
            commandId = Guid.NewGuid(), expectedVersion = 0, action = "move",
            from = new { pile = "tableau", index = 0 }, to = new { pile = "foundation", index = (int)Suit.Clubs }, count = 1
        };
        await player.PostAsJsonAsync($"/api/solo/{first}/actions", move).StatusAsync(HttpStatusCode.NotFound);
        var won = await (await player.PostAsJsonAsync(path + "/actions", move)).JsonAsync();
        var replay = await (await player.PostAsJsonAsync(path + "/actions", move)).JsonAsync();
        Assert.Equal(won.GetRawText(), replay.GetRawText());
        Assert.Equal("won", won.GetProperty("outcome").GetString());
        Assert.Equal(20, won.GetProperty("challenge").GetProperty("progress").GetInt32());

        var overview = await (await player.GetAsync(Challenges)).JsonAsync();
        Assert.True(overview.GetProperty("cleared").GetBoolean());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("activeGameId").ValueKind);
        var second = await GameIdAsync(await player.PostAsync(Challenges, null));
        Assert.NotEqual(first, second);
        await (await player.PostAsJsonAsync($"{Challenges}/{second}/actions", move)).JsonAsync();

        var badges = await (await player.GetAsync("/api/profile/achievements")).JsonAsync();
        Assert.Equal(first, Badge(badges, "first-challenge").GetProperty("earnedGameId").GetGuid());
        Assert.Equal(first, Badge(badges, "foundation-builder").GetProperty("earnedGameId").GetGuid());
        Assert.Equal(1, Badge(badges, "challenge-regular").GetProperty("progress").GetInt32());
        Assert.Equal(0, Badge(badges, "first-win").GetProperty("progress").GetInt32());
        var privateBadges = await (await other.GetAsync("/api/profile/achievements")).JsonAsync();
        Assert.Equal(0, Badge(privateBadges, "first-challenge").GetProperty("progress").GetInt32());

        seed.Parameters.Add("@source", SqlDbType.UniqueIdentifier).Value = first;
        seed.CommandText = """
            INSERT dbo.SoloGames (Id, OwnerId, Outcome, State, Version, DrawCount, TimedOut, IsDaily,
                StartedBeforeScoringCutover, ChallengeDay, ChallengeKind, CompletedAt)
            SELECT NEWID(), OwnerId, 'won', State, 1, 1, 0, 0, 0, DATEADD(day, -days.DaysAgo, @day),
                ChallengeKind, DATEADD(day, -days.DaysAgo, @day)
            FROM dbo.SoloGames CROSS JOIN (VALUES (1), (2), (3), (4)) AS days(DaysAgo)
            WHERE Id = @source;
            """;
        Assert.Equal(4, await seed.ExecuteNonQueryAsync());
        var milestone = await (await player.GetAsync("/api/profile/achievements")).JsonAsync();
        Assert.Equal(5, Badge(milestone, "challenge-regular").GetProperty("progress").GetInt32());
        Assert.Equal(5, Badge(milestone, "challenge-veteran").GetProperty("progress").GetInt32());
    }

    private static async Task<Guid> GameIdAsync(HttpResponseMessage response) => (await response.JsonAsync()).GetProperty("gameId").GetGuid();

    private static JsonElement Badge(JsonElement payload, string id) =>
        Assert.Single(payload.EnumerateArray(), item => item.GetProperty("id").GetString() == id);
}
