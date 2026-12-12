using FluentValidation;

namespace Joelitaire.Modules.Solo;

public sealed class StartWeeklyRunValidator : AbstractValidator<StartWeeklyRun>
{
    public StartWeeklyRunValidator() => RuleFor(command => command.Owner).NotEmpty();
}
