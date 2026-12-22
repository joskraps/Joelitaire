using Mediator;

namespace Joelitaire.Modules.Solo;

public sealed record ReadWeeklyOverview(string Owner, DateOnly? Week, int Page, bool IsDaily = false) : IQuery<WeeklyOverview>;
public sealed record WeeklyOverview(DateTimeOffset Week, DateTimeOffset CurrentWeek, DateTimeOffset ResetAt,
    Guid? ActiveGameId, bool ActiveIsDaily, int AttemptsRemaining, IReadOnlyList<WeeklyStandingView> Standings, bool Solved = false, Guid? PracticeGameId = null);
public sealed record WeeklyStandingView(long Rank, long Score, string DisplayName, bool IsYou, bool InPage, int? SolveAttempt = null);

public sealed record ReadWeeklyHistory(string Owner, int Page, bool IsDaily = false) : IQuery<WeeklyHistoryPage>;
public sealed record WeeklyHistoryPage(IEnumerable<WeeklyHistoryEntry> Games, bool HasMore);
public sealed record WeeklyHistoryEntry(Guid Id, DateTimeOffset? RankedPeriodStart, DateTimeOffset? CompletedAt,
    string Outcome, bool TimedOut, long? Score, int? DailyAttempt = null);
