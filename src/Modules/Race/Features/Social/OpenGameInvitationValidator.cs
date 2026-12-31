using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class OpenGameInvitationValidator : AbstractValidator<OpenGameInvitation>
{
    public OpenGameInvitationValidator() => RuleFor(request => request.Owner).NotEmpty();
}
