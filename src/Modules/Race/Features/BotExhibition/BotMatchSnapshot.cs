namespace Joelitaire.Modules.Race;

internal sealed record BotMatchSnapshot(RaceRunSnapshot Player, RaceRunSnapshot Bot, bool BotPlayedSinceRecycle,
    DateTimeOffset? NextBotActionAt, string? Winner, string? DecidedBy, bool ClockStartsOnPlay = false, DateTimeOffset? ClockStartedAt = null);
