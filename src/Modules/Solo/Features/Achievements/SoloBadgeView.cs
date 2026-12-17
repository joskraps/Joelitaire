namespace Joelitaire.Modules.Solo;

public sealed record SoloBadgeView(string Id, string Name, string Rule, int Goal, int Progress,
    Guid? EarnedGameId, DateTimeOffset? EarnedAt);
