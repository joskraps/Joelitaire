using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RacePlacementAwards(RaceDb db, TimeProvider time)
{
    public async Task<List<(DateTimeOffset PeriodStart, long Rank)>> ReadAsync(string owner, CancellationToken ct)
    {
        var current = RankedPeriod.Week(time.GetUtcNow());
        var starts = await db.Rooms.AsNoTracking()
            .Where(room => room.IsRanked && room.StartsAt < current && room.CompletedAt != null &&
                (room.RankedWinner == "host" || room.RankedWinner == "guest" || room.RankedWinner == "draw") &&
                (room.HostId == owner || room.GuestId == owner))
            .Select(room => room.StartsAt!.Value).Distinct().ToListAsync(ct);

        var awards = new List<(DateTimeOffset, long)>();
        foreach (var week in starts.Select(RankedPeriod.Week).Distinct())
        {
            if (!await RankedStandings.IsFinalAsync(db, week, current, ct))
                continue;

            var standings = await RankedStandings.ReadAsync(db, week, owner, 1, ct);
            if (standings.SingleOrDefault(row => row.PlayerId == owner) is { Rank: <= 3 } placement)
                awards.Add((week, placement.Rank));
        }
        return awards;
    }
}
