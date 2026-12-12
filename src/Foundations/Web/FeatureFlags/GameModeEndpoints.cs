using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Foundations.Web;

public static class GameModeEndpoints
{
    public static RouteGroupBuilder RequireGameMode(this RouteGroupBuilder routes, GameMode mode) =>
        routes.AddEndpointFilter((context, next) =>
            context.HttpContext.RequestServices.GetRequiredService<GameModeAvailability>().Get(mode).Playable
                ? next(context)
                : ValueTask.FromResult<object?>(Results.NotFound()));

    internal static void MapGameModes(this WebApplication app)
    {
        app.MapGet("/api/modes", (GameModeAvailability modes) => Results.Ok(new
        {
            solo = modes.Get(GameMode.Solo),
            weeklySolo = modes.Get(GameMode.WeeklySolo),
            rankedRace = modes.Get(GameMode.RankedRace),
            dailySolo = modes.Get(GameMode.DailySolo),
            privateCoop = modes.Get(GameMode.PrivateCoop),
            sharedBoardCompetition = modes.Get(GameMode.SharedBoardCompetition),
            sameDealRace = modes.Get(GameMode.SameDealRace)
        })).WithTags("Game modes").RequireAuthorization();
    }
}
