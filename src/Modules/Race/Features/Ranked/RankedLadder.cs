namespace Joelitaire.Modules.Race;

public sealed record RankedLadder(DateTimeOffset Week, DateTimeOffset CurrentWeek, DateTimeOffset ResetAt,
    bool IsFinal, IReadOnlyList<RankedStandingView> Standings);
