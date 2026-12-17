using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class SoloPlacementAwards(SoloDb db, TimeProvider time)
{
    public async Task<List<(string Mode, DateTimeOffset PeriodStart, long Rank)>> ReadAsync(string owner, CancellationToken ct)
    {
        var today = DailyPeriod.Start(time.GetUtcNow());
        var thisWeek = WeeklyPeriod.Start(today);
        var periods = await db.Games.AsNoTracking()
            .Where(game => game.OwnerId == owner && game.RankedPeriodStart != null &&
                game.RankedPeriodStart < (game.IsDaily ? today : thisWeek) &&
                (game.Outcome == "won" || game.Outcome == "lost") && game.Score != null)
            .Where(game => !db.Games.Any(pending => pending.RankedPeriodStart == game.RankedPeriodStart &&
                pending.IsDaily == game.IsDaily && pending.Outcome == "inProgress"))
            .Select(game => new { Start = game.RankedPeriodStart!.Value, game.IsDaily })
            .Distinct().ToListAsync(ct);

        var awards = new List<(string, DateTimeOffset, long)>();
        foreach (var period in periods)
        {
            var standings = await WeeklyStandings.ReadAsync(db, period.Start, owner, 1, ct, daily: period.IsDaily);
            if (standings.SingleOrDefault(row => row.OwnerId == owner) is { Rank: <= 3 } placement)
                awards.Add((period.IsDaily ? "daily-solo" : "weekly-solo", period.Start, placement.Rank));
        }
        return awards;
    }
}
