using FluentValidation;

namespace Joelitaire.Modules.Accounts;

public sealed class DeleteAccountValidator : AbstractValidator<DeleteAccount>
{
    public DeleteAccountValidator()
    {
        RuleFor(command => command.Confirmation).Equal("DELETE");
        RuleFor(command => command.Password).MaximumLength(128);
    }
}
