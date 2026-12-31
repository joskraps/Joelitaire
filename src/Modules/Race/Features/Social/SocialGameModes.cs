using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

public sealed class SocialGameModes(IGameModeAvailability modes)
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
