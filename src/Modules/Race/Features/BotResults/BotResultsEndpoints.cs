using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal static class BotResultsEndpoints
{
    private const int PageSize = 20;

    internal static void MapBotResults(this WebApplication app)
    {
        var routes = app.MapGroup("/api/profile/bot-races").WithTags("Bot Exhibition").RequireAuthorization();
        routes.MapGet("/", ReadHistoryAsync);
        routes.MapGet("/fastest", ReadFastestAsync);
    }

    private static async Task<IResult> ReadHistoryAsync(int? page, ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var number = page ?? 1;
        if (number < 1 || number > int.MaxValue / PageSize)
            return Results.BadRequest("Choose a valid page.");

        var owner = PlayerSession.UserId(identity);
        var games = await db.BotMatches.AsNoTracking()
            .Where(item => item.OwnerId == owner && item.CompletedAt != null)
            .OrderByDescending(item => item.CompletedAt).ThenByDescending(item => item.Id)
            .Skip((number - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);

        return Results.Ok(new
        {
            games = games.Take(PageSize).Select(item => new BotRaceResult(item.Id, item.CompletedAt!.Value,
                item.DrawCount, item.CountdownMinutes, item.GuaranteedSolvable, item.Difficulty.ToString().ToLowerInvariant(),
                item.Winner!, item.DecidedBy!, item.PlayerScore, item.BotScore, item.PlayerStatus!,
                item.BotStatus!, item.PlayerMilliseconds!.Value, item.BotMilliseconds!.Value)),
            hasMore = games.Count > PageSize
        });
    }

    internal static async Task<IResult> ReadFastestAsync(ClaimsPrincipal identity, RaceDb db, CancellationToken ct)
    {
        var owner = PlayerSession.UserId(identity);
        var times = await db.Database.SqlQuery<FastBotTime>($"""
            SELECT [Id], [CompletedAt], [DrawCount], [CountdownMinutes], [GuaranteedSolvable], [Difficulty], [PlayerMilliseconds], [Rank]
            FROM (
                SELECT [Id], [CompletedAt], [DrawCount], [CountdownMinutes], [GuaranteedSolvable], [Difficulty], [PlayerMilliseconds],
                    ROW_NUMBER() OVER (
                        PARTITION BY [DrawCount], [CountdownMinutes], [GuaranteedSolvable], [Difficulty]
                        ORDER BY [PlayerMilliseconds], [CompletedAt] DESC, [Id] DESC
                    ) AS [Rank]
                FROM [BotMatches]
                WHERE [OwnerId] = {owner} AND [PlayerStatus] = 'completed'
                    AND [CompletedAt] IS NOT NULL AND [PlayerMilliseconds] IS NOT NULL
            ) AS [Ranked]
            WHERE [Rank] <= 10
            """).ToListAsync(ct);

        return Results.Ok(times.GroupBy(item => new { item.DrawCount, item.CountdownMinutes, item.GuaranteedSolvable, item.Difficulty })
            .OrderBy(group => group.Key.DrawCount).ThenBy(group => group.Key.CountdownMinutes).ThenBy(group => group.Key.Difficulty)
            .Select(group => new
            {
                group.Key.DrawCount,
                group.Key.CountdownMinutes,
                group.Key.GuaranteedSolvable,
                difficulty = ((BotDifficulty)group.Key.Difficulty).ToString().ToLowerInvariant(),
                times = group.OrderBy(item => item.Rank).Select(item => new { item.Id, item.CompletedAt, item.PlayerMilliseconds })
            }));
    }
}
