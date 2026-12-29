namespace Joelitaire.Modules.Race;

public sealed record RankedHistoryEntry(Guid Id, DateTimeOffset StartsAt, DateTimeOffset CompletedAt,
    string Result, long? Score, string? DecidedBy);
