namespace Joelitaire.Modules.Race;

internal sealed record PlayerRaceSnapshot(RaceRunSnapshot Host, RaceRunSnapshot Guest, string? Winner, string? DecidedBy,
    bool ClockStartsOnPlay = false, DateTimeOffset? ClockStartedAt = null);
