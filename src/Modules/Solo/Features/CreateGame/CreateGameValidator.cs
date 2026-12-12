using FluentValidation;

namespace Joelitaire.Modules.Solo;

public sealed class CreateGameValidator : AbstractValidator<CreateGameCommand>
{
    internal const string InvalidSettings = "Choose draw one or draw three and a timer of 1–30 minutes.";

    public CreateGameValidator()
    {
        RuleFor(command => command.DrawCount).Must(count => count is 1 or 3).WithMessage(InvalidSettings);
        RuleFor(command => command.TimerMinutes).InclusiveBetween(1, 30).WithMessage(InvalidSettings);
    }
}
