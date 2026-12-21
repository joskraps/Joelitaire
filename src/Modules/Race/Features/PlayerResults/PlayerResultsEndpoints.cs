using Joelitaire.Foundations.Persistence;
using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class PlayerResultsEndpoints
{
    private const int PageSize = 20;

    internal static void MapPlayerResults(this WebApplication app)
    {
        var routes = app.MapGroup("/api/profile/player-races").WithTags("Player Exhibition").RequireAuthorization();
        routes.MapGet("/", ReadHistoryAsync);
        routes.MapGet("/fastest", ReadFastestAsync);
    }

    private static async Task<IResult> ReadHistoryAsync(int? page, ClaimsPrincipal identity, RaceDb db,
        UserManager<IdentityUser> users, CancellationToken ct)
    {
        var number = page ?? 1;
        if (number < 1 || number > int.MaxValue / PageSize)
            return Results.BadRequest("Choose a valid page.");

        var owner = PlayerSession.UserId(identity);
        var rooms = await db.Rooms.AsNoTracking()
            .Where(room => !room.IsRanked && room.CompletedAt != null && (room.HostId == owner || room.GuestId == owner))
            .OrderByDescending(room => room.CompletedAt).ThenByDescending(room => room.Id)
            .Skip((number - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);
        var opponentIds = rooms.Select(room => room.HostId == owner ? room.GuestId! : room.HostId).Distinct().ToArray();
        var names = await users.Users.Where(user => opponentIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.UserName, ct);

        return Results.Ok(new
        {
            hasMore = rooms.Count > PageSize,
            games = rooms.Take(PageSize).Select(room =>
            {
                var host = room.HostId == owner;
                var match = room.RestoreMatch();
                var player = match.Run(host);
                var opponent = match.Run(!host);
                var opponentId = host ? room.GuestId! : room.HostId;
                var clockStart = match.ClockStart(room.StartsAt!.Value);
                return new
                {
                    room.Id, room.CompletedAt, room.DrawCount, room.CountdownMinutes, room.GuaranteedSolvable,
                    opponent = opponentId.StartsWith(AccountDeletionSql.AnonymousPrefix, StringComparison.Ordinal)
                        ? "Deleted player" : names.GetValueOrDefault(opponentId) ?? "Player",
                    winner = match.Winner == "draw" ? "draw" : match.Winner == (host ? "host" : "guest") ? "player" : "opponent",
                    match.DecidedBy,
                    playerScore = player.Score, opponentScore = opponent.Score,
                    playerStatus = player.Status, opponentStatus = opponent.Status,
                    playerMilliseconds = Elapsed(player, clockStart), opponentMilliseconds = Elapsed(opponent, clockStart)
                };
            })
        });
    }

    private static long Elapsed(RaceRun run, DateTimeOffset? clockStart) =>
        clockStart is { } start ? Math.Max(0, (long)(run.EndedAt!.Value - start).TotalMilliseconds) : 0;

    internal static async Task<IResult> ReadFastestAsync(ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var owner = PlayerSession.UserId(identity);
        var times = await db.Database.SqlQuery<FastPlayerTime>($"""
            SELECT [Id], [CompletedAt], [DrawCount], [CountdownMinutes], [GuaranteedSolvable], [PlayerMilliseconds], [Rank]
            FROM (
                SELECT [Id], [CompletedAt], [DrawCount], [CountdownMinutes], [GuaranteedSolvable], [PlayerMilliseconds],
                    ROW_NUMBER() OVER (
                        PARTITION BY [DrawCount], [CountdownMinutes], [GuaranteedSolvable]
                        ORDER BY [PlayerMilliseconds], [CompletedAt] DESC, [Id] DESC
                    ) AS [Rank]
                FROM (
                    SELECT [Id], [CompletedAt], [DrawCount], [CountdownMinutes], [GuaranteedSolvable],
                        DATEDIFF_BIG(microsecond,
                            COALESCE(TRY_CONVERT(datetimeoffset, JSON_VALUE([MatchState], '$.ClockStartedAt')), [StartsAt]),
                            TRY_CONVERT(datetimeoffset,
                            CASE WHEN [HostId] = {owner} THEN JSON_VALUE([MatchState], '$.Host.EndedAt')
                                 ELSE JSON_VALUE([MatchState], '$.Guest.EndedAt') END)) / 1000 AS [PlayerMilliseconds]
                    FROM [RaceRooms]
                    WHERE [IsRanked] = 0 AND [CompletedAt] IS NOT NULL AND ([HostId] = {owner} OR [GuestId] = {owner})
                        AND CASE WHEN [HostId] = {owner} THEN JSON_VALUE([MatchState], '$.Host.Status')
                                 ELSE JSON_VALUE([MatchState], '$.Guest.Status') END = 'completed'
                ) AS [CompletedRuns]
                WHERE [PlayerMilliseconds] IS NOT NULL
            ) AS [Ranked]
            WHERE [Rank] <= 10
            """).ToListAsync(ct);

        return Results.Ok(times.GroupBy(item => new { item.DrawCount, item.CountdownMinutes, item.GuaranteedSolvable })
            .OrderBy(group => group.Key.DrawCount).ThenBy(group => group.Key.CountdownMinutes)
            .ThenBy(group => group.Key.GuaranteedSolvable)
            .Select(group => new
            {
                group.Key.DrawCount, group.Key.CountdownMinutes, group.Key.GuaranteedSolvable,
                times = group.OrderBy(item => item.Rank).Select(item => new { item.Id, item.CompletedAt, item.PlayerMilliseconds })
            }));
    }
}
