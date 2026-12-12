namespace Joelitaire.Modules.Race;

internal sealed record FastPlayerTime(Guid Id, DateTimeOffset CompletedAt, int DrawCount, int? CountdownMinutes,
    bool GuaranteedSolvable, long PlayerMilliseconds, long Rank);
