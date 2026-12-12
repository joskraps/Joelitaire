using FluentValidation;

namespace Joelitaire.Modules.Solo;

public sealed class ReadWeeklyOverviewValidator : AbstractValidator<ReadWeeklyOverview>
{
    public ReadWeeklyOverviewValidator(TimeProvider clock)
    {
        RuleFor(query => query.Page).InclusiveBetween(1, 100000);
        RuleFor(query => query.Week).Must((query, day) => day is null ||
            ((query.IsDaily || day.Value.DayOfWeek == DayOfWeek.Monday) &&
             day.Value <= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)))
            .WithMessage("Choose a valid current or past ladder period.");
    }
}

public sealed class ReadWeeklyHistoryValidator : AbstractValidator<ReadWeeklyHistory>
{
    public ReadWeeklyHistoryValidator() => RuleFor(query => query.Page).InclusiveBetween(1, 100000);
}
