namespace Joelitaire.Modules.Race;

public sealed record RaceBadgeView(string Id, string Name, string Rule, Guid? EarnedGameId, DateTimeOffset? EarnedAt);
