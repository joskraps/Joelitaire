namespace Joelitaire.Modules.Race;

internal sealed record BotRaceResult(Guid Id, DateTimeOffset CompletedAt, int DrawCount, int? CountdownMinutes, bool GuaranteedSolvable,
    string Difficulty, string Winner, string DecidedBy, long? PlayerScore, long? BotScore, string PlayerStatus,
    string BotStatus, long PlayerMilliseconds, long BotMilliseconds);
