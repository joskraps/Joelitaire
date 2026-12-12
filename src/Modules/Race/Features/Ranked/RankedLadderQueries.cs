using FluentValidation;
using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ReadRankedStandings(string Player, DateOnly? Week, int Page) : IQuery<RankedLadder>;
public sealed record RankedLadder(DateTimeOffset Week, DateTimeOffset CurrentWeek, DateTimeOffset ResetAt,
    bool IsFinal, IReadOnlyList<RankedStandingView> Standings);
public sealed record RankedStandingView(long Rank, int Points, int Wins, int Draws, int Losses,
    string DisplayName, bool IsYou, bool InPage);

public sealed record ReadRankedHistory(string Player, int Page) : IQuery<RankedHistoryPage>;
public sealed record RankedHistoryPage(IEnumerable<RankedHistoryEntry> Games, bool HasMore);
public sealed record RankedHistoryEntry(Guid Id, DateTimeOffset StartsAt, DateTimeOffset CompletedAt,
    string Result, long? Score, string? DecidedBy);

public sealed class ReadRankedStandingsValidator : AbstractValidator<ReadRankedStandings>
{
    public ReadRankedStandingsValidator(TimeProvider clock)
    {
        RuleFor(query => query.Page).InclusiveBetween(1, 100000);
        RuleFor(query => query.Week).Must(day => day is null ||
            (day.Value.DayOfWeek == DayOfWeek.Monday &&
             day.Value <= DateOnly.FromDateTime(RankedPeriod.Week(clock.GetUtcNow()).UtcDateTime)));
    }
}

public sealed class ReadRankedHistoryValidator : AbstractValidator<ReadRankedHistory>
{
    public ReadRankedHistoryValidator() => RuleFor(query => query.Page).InclusiveBetween(1, 100000);
}
