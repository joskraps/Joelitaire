using Joelitaire.Modules.Gameplay;

internal static class GameModeEndpoints
{
    internal static void MapGameModes(this WebApplication app)
    {
        app.MapGet("/api/modes", (IGameModeAvailability modes) => Results.Ok(new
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
