using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed record RankedStanding(string PlayerId, long Rank, int Points, int Wins, int Draws, int Losses, bool InPage);

internal static class RankedStandings
{
    internal static async Task<bool> IsFinalAsync(RaceDb db, DateTimeOffset week, DateTimeOffset current, CancellationToken ct) =>
        week < current && !await db.Rooms.AnyAsync(room => room.IsRanked && room.CompletedAt == null &&
            ((room.StartsAt >= week && room.StartsAt < week.AddDays(7)) ||
            (room.StartsAt == null && room.NextUpdateAt >= week.AddSeconds(RaceRoom.ScreenLoadSeconds) &&
                room.NextUpdateAt < week.AddDays(7).AddSeconds(RaceRoom.ScreenLoadSeconds))), ct).ConfigureAwait(false);

    internal static Task<List<RankedStanding>> ReadAsync(RaceDb db, DateTimeOffset week, string player, int page, CancellationToken ct)
    {
        var offset = (page - 1) * 20;
        return db.Database.SqlQuery<RankedStanding>($"""
            WITH [Results] AS (
                SELECT [HostId], [GuestId], [RankedWinner] FROM [RaceRooms]
                WHERE [IsRanked] = 1 AND [StartsAt] >= {week} AND [StartsAt] < {week.AddDays(7)}
                    AND [RankedWinner] IN ('host', 'guest', 'draw') AND [CompletedAt] IS NOT NULL
            ), [Contributions] AS (
                SELECT [HostId] AS [PlayerId], 'host' AS [Seat], [RankedWinner] FROM [Results]
                UNION ALL
                SELECT [GuestId], 'guest', [RankedWinner] FROM [Results]
            ), [Totals] AS (
                SELECT [PlayerId], SUM(CASE WHEN [RankedWinner] = [Seat] THEN 1 ELSE 0 END) AS [Wins],
                    SUM(CASE WHEN [RankedWinner] = 'draw' THEN 1 ELSE 0 END) AS [Draws],
                    SUM(CASE WHEN [RankedWinner] <> [Seat] AND [RankedWinner] <> 'draw' THEN 1 ELSE 0 END) AS [Losses]
                FROM [Contributions] WHERE [PlayerId] NOT LIKE 'deleted:%' GROUP BY [PlayerId]
            ), [Rankings] AS (
                SELECT *, [Wins] * 3 + [Draws] AS [Points],
                    RANK() OVER (ORDER BY [Wins] * 3 + [Draws] DESC, [Wins] DESC) AS [Rank],
                    ROW_NUMBER() OVER (ORDER BY [Wins] * 3 + [Draws] DESC, [Wins] DESC, [PlayerId]) AS [Position]
                FROM [Totals]
            )
            SELECT [PlayerId], [Rank], [Points], [Wins], [Draws], [Losses],
                CAST(CASE WHEN [Position] > {offset} AND [Position] <= {offset + 20} THEN 1 ELSE 0 END AS bit) AS [InPage]
            FROM [Rankings] WHERE ([Position] > {offset} AND [Position] <= {offset + 20}) OR [PlayerId] = {player}
            ORDER BY [Position]
            """).ToListAsync(ct);
    }
}
