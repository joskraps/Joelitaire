using FluentValidation;

namespace Joelitaire.Modules.Accounts;

public sealed class ResetPasswordValidator : AbstractValidator<ResetPassword>
{
    public ResetPasswordValidator()
    {
        RuleFor(command => command.User).NotEmpty().MaximumLength(450);
        RuleFor(command => command.Token).NotEmpty().MaximumLength(2048);
        RuleFor(command => command.NewPassword).NotEmpty().Length(12, 128);
    }
}
