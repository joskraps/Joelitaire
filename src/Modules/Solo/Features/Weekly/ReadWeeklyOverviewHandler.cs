using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class ReadWeeklyOverviewHandler(SoloDb db, UserManager<IdentityUser> users, TimeProvider clock)
    : IQueryHandler<ReadWeeklyOverview, WeeklyOverview>
{
    public async ValueTask<WeeklyOverview> Handle(ReadWeeklyOverview query, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        var current = query.IsDaily ? DailyPeriod.Start(now) : WeeklyPeriod.Start(now);
        var selected = query.Week is { } day
            ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : current;
        var owner = query.Owner;
        var active = await db.Games.Where(game => game.OwnerId == owner && game.RankedPeriodStart != null && game.Outcome == "inProgress")
            .Select(game => new { game.Id, game.IsDaily }).SingleOrDefaultAsync(cancellation).ConfigureAwait(false);
        var count = await db.Games.CountAsync(game => game.OwnerId == owner && game.RankedPeriodStart == current && game.IsDaily == query.IsDaily &&
            game.Outcome != "void", cancellation).ConfigureAwait(false);
        var standings = await WeeklyStandings.ReadAsync(db, selected, owner, query.Page, cancellation, query.IsDaily).ConfigureAwait(false);
        var rows = new List<WeeklyStandingView>();
        foreach (var row in standings)
        {
            cancellation.ThrowIfCancellationRequested();
            var user = await users.FindByIdAsync(row.OwnerId).ConfigureAwait(false);
            var display = user is null ? null : (await users.GetClaimsAsync(user).ConfigureAwait(false))
                .FirstOrDefault(claim => claim.Type == "joelitaire:display_name")?.Value;
            rows.Add(new(row.Rank, row.Score, display ?? user?.UserName ?? "Player", row.OwnerId == owner, row.InPage));
        }

        return new(selected, current, current.AddDays(query.IsDaily ? 1 : 7), active?.Id, active?.IsDaily ?? false,
            Math.Max(0, (query.IsDaily ? 1 : WeeklyPeriod.AttemptLimit) - count), rows);
    }
}
