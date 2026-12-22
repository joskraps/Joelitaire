using FluentValidation;
using Mediator;

namespace Joelitaire.Modules.Solo;

public sealed record StartDailyRun(string Owner, bool Practice = false) : ICommand<WeeklyRunStart>;

public sealed class StartDailyRunValidator : AbstractValidator<StartDailyRun>
{
    public StartDailyRunValidator() => RuleFor(command => command.Owner).NotEmpty();
}

public sealed class StartDailyRunHandler(SoloDb database, TimeProvider time) : ICommandHandler<StartDailyRun, WeeklyRunStart>
{
    public ValueTask<WeeklyRunStart> Handle(StartDailyRun command, CancellationToken cancellation) =>
        StartWeeklyRunHandler.StartAsync(database, time, command.Owner, daily: true, cancellation, command.Practice);
}
