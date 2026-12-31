using Joelitaire.Modules.Gameplay;
using Microsoft.Extensions.Options;

internal sealed class GameModeAvailability(IOptionsMonitor<GameModeOptions> options, IConfiguration configuration) : IGameModeAvailability
{
    public GameModeView Get(GameMode mode)
    {
        var flags = options.CurrentValue;
        var enabled = mode switch
        {
            GameMode.Solo => flags.Solo,
            GameMode.WeeklySolo => flags.WeeklySolo,
            GameMode.RankedRace => flags.RankedRace,
            GameMode.DailySolo => flags.DailySolo,
            GameMode.PrivateCoop => flags.PrivateCoop,
            GameMode.SharedBoardCompetition => flags.SharedBoardCompetition,
            GameMode.SameDealRace => flags.SameDealRace,
            _ => false
        };
        return new GameModeView(enabled, mode is GameMode.Solo or GameMode.PrivateCoop or GameMode.SharedBoardCompetition or GameMode.WeeklySolo or GameMode.DailySolo or GameMode.RankedRace || (mode == GameMode.SameDealRace && configuration.GetValue<bool>("RaceLobbyPreview")));
    }
}
