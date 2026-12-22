using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class ReadWeeklyHistoryHandler(SoloDb db) : IQueryHandler<ReadWeeklyHistory, WeeklyHistoryPage>
{
    public async ValueTask<WeeklyHistoryPage> Handle(ReadWeeklyHistory query, CancellationToken cancellation)
    {
        var runs = await db.Games.AsNoTracking().Where(game => game.OwnerId == query.Owner &&
                game.RankedPeriodStart != null && game.IsDaily == query.IsDaily && game.Outcome != "inProgress")
            .OrderByDescending(game => game.CompletedAt).ThenByDescending(game => game.Id)
            .Skip((query.Page - 1) * 20).Take(21)
            .Select(game => new WeeklyHistoryEntry(game.Id, game.RankedPeriodStart, game.CompletedAt,
                game.Outcome, game.TimedOut, game.Score, game.IsDaily ? game.DailyAttempt ?? 1 : null))
            .ToListAsync(cancellation).ConfigureAwait(false);
        return new(runs.Take(20), runs.Count > 20);
    }
}
