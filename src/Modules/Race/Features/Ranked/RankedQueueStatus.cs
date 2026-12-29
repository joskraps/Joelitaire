namespace Joelitaire.Modules.Race;

public sealed record RankedQueueStatus(string Status, Guid? MatchId = null, Guid? OfferId = null,
    DateTimeOffset? ReadyUntil = null, bool Accepted = false, DateTimeOffset? RetryAt = null);
