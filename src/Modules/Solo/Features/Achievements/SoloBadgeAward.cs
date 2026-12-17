namespace Joelitaire.Modules.Solo;

internal sealed record SoloBadgeAward(string OwnerId, string BadgeId, Guid GameId, DateTimeOffset? EarnedAt);
