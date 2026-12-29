using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal sealed class SocialGameModes(GameModeAvailability modes)
{
    private static readonly Dictionary<string, GameMode> GameModes = new()
    {
        ["coop"] = GameMode.PrivateCoop,
        ["race"] = GameMode.SameDealRace,
        ["competition"] = GameMode.SharedBoardCompetition,
    };

    internal bool IsPlayable(string mode) => GameModes.TryGetValue(mode, out var flag) && modes.Get(flag).Playable;

    internal string[] PlayableModes() => GameModes.Keys.Where(IsPlayable).ToArray();
}
