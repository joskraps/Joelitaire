using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RaceResultsReader
{
    private readonly RaceDb database;

    internal RaceResultsReader(RaceDb database) => this.database = database;

    public async Task<CompetitionTotals> ReadCompetitionTotalsAsync(string owner, CancellationToken ct)
    {
        var totals = await database.CoopRooms.AsNoTracking().Where(room => room.Competitive && room.CompletedAt != null &&
            room.Status != "cancelled" && (room.HostId == owner || room.GuestId == owner))
            .GroupBy(room => room.Status == "abandoned" ? "abandoned" : room.Winner == "draw" ? "draw" :
                room.Winner == (room.HostId == owner ? "host" : "guest") ? "win" : "loss")
            .Select(group => new { Outcome = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Outcome, row => row.Count, ct);
        return new(totals.GetValueOrDefault("win"), totals.GetValueOrDefault("loss"),
            totals.GetValueOrDefault("draw"), totals.GetValueOrDefault("abandoned"));
    }

    public async Task<CoopTotals> ReadCoopTotalsAsync(string owner, CancellationToken ct)
    {
        var totals = await database.CoopRooms.AsNoTracking().Where(room => !room.Competitive && room.CompletedAt != null &&
            (room.HostId == owner || room.GuestId == owner)).GroupBy(room => room.Status)
            .Select(group => new { Outcome = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Outcome, row => row.Count, ct);
        return new(totals.GetValueOrDefault("won"), totals.GetValueOrDefault("lost"), totals.GetValueOrDefault("abandoned"));
    }

    public async Task<RaceTotals> ReadBotTotalsAsync(string owner, CancellationToken cancellation)
    {
        var totals = await database.BotMatches.AsNoTracking()
            .Where(match => match.OwnerId == owner && match.CompletedAt != null && match.Winner != null)
            .GroupBy(match => match.Winner!)
            .Select(group => new RaceOutcomeTotal(group.Key, group.Count()))
            .ToDictionaryAsync(item => item.Outcome, item => item.Count, cancellation);

        return new(totals.GetValueOrDefault("player"), totals.GetValueOrDefault("bot"), totals.GetValueOrDefault("draw"));
    }

    public async Task<RaceTotals> ReadPlayerTotalsAsync(string owner, CancellationToken cancellation)
    {
        var outcomes = await database.Database.SqlQuery<RaceOutcomeTotal>($"""
            SELECT [Outcome], COUNT(*) AS [Count]
            FROM (
                SELECT CASE
                    WHEN JSON_VALUE([MatchState], '$.Winner') = 'draw' THEN 'draw'
                    WHEN (JSON_VALUE([MatchState], '$.Winner') = 'host' AND [HostId] = {owner})
                        OR (JSON_VALUE([MatchState], '$.Winner') = 'guest' AND [GuestId] = {owner}) THEN 'win'
                    ELSE 'loss'
                END AS [Outcome]
                FROM [RaceRooms]
                WHERE [IsRanked] = 0 AND [CompletedAt] IS NOT NULL AND ([HostId] = {owner} OR [GuestId] = {owner})
                    AND JSON_VALUE([MatchState], '$.Winner') IN ('host', 'guest', 'draw')
            ) AS [Results]
            GROUP BY [Outcome]
            """).ToListAsync(cancellation);

        var totals = outcomes.ToDictionary(item => item.Outcome, item => item.Count);
        return new(totals.GetValueOrDefault("win"), totals.GetValueOrDefault("loss"), totals.GetValueOrDefault("draw"));
    }
}
