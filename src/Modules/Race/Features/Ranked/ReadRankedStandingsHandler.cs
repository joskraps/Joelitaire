using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class ReadRankedStandingsHandler(RaceDb db, UserManager<IdentityUser> users, TimeProvider time)
    : IQueryHandler<ReadRankedStandings, RankedLadder>
{
    public async ValueTask<RankedLadder> Handle(ReadRankedStandings query, CancellationToken cancellationToken)
    {
        var current = RankedPeriod.Week(time.GetUtcNow());
        var week = query.Week is { } day
            ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : current;
        var final = week < current && !await db.Rooms.AnyAsync(room => room.IsRanked && room.StartsAt >= week &&
            room.StartsAt < week.AddDays(7) && room.CompletedAt == null, cancellationToken).ConfigureAwait(false);
        var data = await RankedStandings.ReadAsync(db, week, query.Player, query.Page, cancellationToken).ConfigureAwait(false);
        var rows = new List<RankedStandingView>();
        foreach (var row in data)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await users.FindByIdAsync(row.PlayerId).ConfigureAwait(false);
            var displayName = user is null ? null : (await users.GetClaimsAsync(user).ConfigureAwait(false))
                .FirstOrDefault(claim => claim.Type == "joelitaire:display_name")?.Value;
            rows.Add(new(row.Rank, row.Points, row.Wins, row.Draws, row.Losses,
                displayName ?? user?.UserName ?? "Player", row.PlayerId == query.Player, row.InPage));
        }
        return new(week, current, current.AddDays(7), final, rows);
    }
}
