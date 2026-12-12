namespace Joelitaire.Modules.Solo;

internal sealed record RankedSoloScore(Guid Id, string Outcome, DateTimeOffset? CompletedAt, int DrawCount,
    long Score, bool TimedOut, bool Timed, int? TimerMinutes, long Rank);
