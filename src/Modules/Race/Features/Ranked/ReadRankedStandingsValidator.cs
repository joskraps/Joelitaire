using FluentValidation;

namespace Joelitaire.Modules.Race;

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
