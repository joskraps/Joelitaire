namespace Joelitaire.Modules.Race;

internal sealed record FastBotTime(Guid Id, DateTimeOffset CompletedAt, int DrawCount, int? CountdownMinutes, bool GuaranteedSolvable,
    int Difficulty, long PlayerMilliseconds, long Rank);
