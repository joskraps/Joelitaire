namespace Joelitaire.Modules.Race;

internal sealed record PlayerRaceSnapshot(RaceRunSnapshot Host, RaceRunSnapshot Guest, string? Winner, string? DecidedBy);
