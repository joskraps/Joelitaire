using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class PlacementAwardEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Awards = "/api/profile/placement-awards";
    private const string Achievements = "/api/profile/achievements";

    [SqlServerFact]
    public async Task Awards_follow_final_standings_and_race_badges_distinguish_wins_from_clears()
    {
        using var player = fixture.CreatePlayerClient();
        using var stranger = fixture.CreatePlayerClient();
        await player.GetAsync(Awards).StatusAsync(HttpStatusCode.Unauthorized);
        await player.RegisterAsync();
        await stranger.RegisterAsync();
        var game = await (await player.PostAsJsonAsync("/api/solo/", new { drawCount = 1 })).JsonAsync(HttpStatusCode.Created);
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await using var seed = sql.CreateCommand();
        seed.Parameters.Add("@game", SqlDbType.UniqueIdentifier).Value = game.GetProperty("id").GetGuid();
        seed.CommandText = """
            DECLARE @owner nvarchar(450), @board nvarchar(max);
            SELECT @owner = OwnerId, @board = State FROM dbo.SoloGames WHERE Id = @game;
            DECLARE @week datetimeoffset = '2026-01-05', @day datetimeoffset = '2026-01-06';
            INSERT INTO dbo.SoloGames (Id, OwnerId, Outcome, State, Version, DrawCount, TimedOut,
                IsDaily, StartedBeforeScoringCutover, RankedPeriodStart, Score, Deadline, CompletedAt)
            SELECT NEWID(), entry.Owner, entry.Outcome, @board, 1, 1, 0, entry.IsDaily, 0,
                entry.PeriodStart, entry.Score, DATEADD(minute, 10, entry.PeriodStart),
                DATEADD(second, entry.Elapsed, entry.PeriodStart)
            FROM (VALUES
                (@owner, 'won', 1, @day, 1000, 80),
                ('faster', 'won', 1, @day, 1000, 60),
                ('also-faster', 'won', 1, @day, 1000, 60),
                ('tied-third', 'won', 1, @day, 1000, 80),
                (@owner, 'lost', 0, @week, 20, 200),
                (@owner, 'won', 0, @week, 1000, 140),
                ('tied-first', 'won', 0, @week, 1000, 170),
                ('void-score', 'void', 0, @week, 2000, 300),
                ('pending-solo', 'inProgress', 0, @week, NULL, NULL)
            ) AS entry(Owner, Outcome, IsDaily, PeriodStart, Score, Elapsed);
            UPDATE dbo.SoloGames SET Deadline = NULL WHERE OwnerId = 'pending-solo';

            INSERT INTO dbo.BotMatches (Id, OwnerId, DrawCount, GuaranteedSolvable, Difficulty,
                StartsAt, Active, CompletedAt, Winner, PlayerStatus, Revision, State, StartedBeforeScoringCutover)
            VALUES (NEWID(), @owner, 1, 0, 0, @week, 0, @day, 'player', 'timedOut', 1, '{}', 0);
            INSERT INTO dbo.RaceRooms (Id, HostId, GuestId, IsRanked, RankedWinner, DrawCount, GuaranteedSolvable,
                HostReady, GuestReady, StartsAt, CompletedAt, MatchState, StartedBeforeScoringCutover)
            VALUES
                (NEWID(), 'other-seat', @owner, 0, NULL, 1, 0, 1, 1, @week, @day,
                    '{"Winner":"guest","Host":{"Status":"conceded"},"Guest":{"Status":"completed"}}', 0),
                (NEWID(), @owner, 'opponent', 1, 'host', 1, 0, 1, 1, @week, @day,
                    '{"Host":{"Status":"completed"},"Guest":{"Status":"conceded"}}', 0),
                (NEWID(), 'opponent', @owner, 1, 'void', 1, 0, 1, 1, @week, @day,
                    '{"Guest":{"Status":"completed"}}', 0),
                (NEWID(), 'draw-a', 'draw-b', 1, 'draw', 1, 0, 1, 1, @week, @day, '{}', 0),
                (NEWID(), 'draw-a', 'draw-c', 1, 'draw', 1, 0, 1, 1, @week, @day, '{}', 0),
                (NEWID(), 'draw-a', 'draw-d', 1, 'draw', 1, 0, 1, 1, @week, @day, '{}', 0),
                (NEWID(), 'pending-host', 'pending-guest', 1, NULL, 1, 0, 1, 1, @week, NULL, NULL, 0);
            """;
        await seed.ExecuteNonQueryAsync();

        var response = await player.GetAsync(Awards);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(("daily-solo", 3), Placement(Assert.Single((await response.JsonAsync()).EnumerateArray())));

        var badges = (await (await player.GetAsync(Achievements)).JsonAsync()).EnumerateArray()
            .ToDictionary(badge => badge.GetProperty("id").GetString()!, badge => badge.GetProperty("progress").GetInt32());
        foreach (var id in new[] { "daily-clear", "weekly-clear", "bot-race-win", "player-race-win", "player-race-clear",
                     "ranked-race-win", "ranked-race-clear" })
            Assert.Equal(1, badges[id]);
        Assert.Equal(0, badges["bot-race-clear"]);

        seed.CommandText = """
            UPDATE dbo.SoloGames SET Outcome = 'void' WHERE OwnerId = 'pending-solo';
            UPDATE dbo.RaceRooms SET RankedWinner = 'void', CompletedAt = SYSDATETIMEOFFSET()
            WHERE HostId = 'pending-host';
            """;
        await seed.ExecuteNonQueryAsync();
        var final = (await (await player.GetAsync(Awards)).JsonAsync()).EnumerateArray().Select(Placement);
        Assert.Equal(new[] { ("daily-solo", 3), ("ranked-race", 1), ("weekly-solo", 1) }, final);
        Assert.Empty((await (await stranger.GetAsync(Awards)).JsonAsync()).EnumerateArray());
    }

    private static (string, int) Placement(JsonElement award) =>
        (award.GetProperty("mode").GetString()!, award.GetProperty("rank").GetInt32());
}
