namespace Joelitaire.Modules.Race;

internal sealed record StartBotMatch(int DrawCount, int? CountdownMinutes, string Difficulty, bool GuaranteedSolvable = false)
{
    internal BotDifficulty? GetDifficulty() => Difficulty switch
    {
        "relaxed" => BotDifficulty.Relaxed,
        "standard" => BotDifficulty.Standard,
        "quick" => BotDifficulty.Quick,
        _ => null
    };
}
