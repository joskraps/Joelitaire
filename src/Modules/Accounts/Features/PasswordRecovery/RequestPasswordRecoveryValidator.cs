using FluentValidation;

namespace Joelitaire.Modules.Accounts;

public sealed class RequestPasswordRecoveryValidator : AbstractValidator<RequestPasswordRecovery>
{
    public RequestPasswordRecoveryValidator() => RuleFor(command => command.Username).NotEmpty().Length(3, 64);
}
