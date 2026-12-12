namespace Joelitaire.Modules.Solo;

public sealed record SoloHistoryEntry(Guid Id, string Outcome, DateTimeOffset? CompletedAt, int DrawCount, long? Score, bool TimedOut);
