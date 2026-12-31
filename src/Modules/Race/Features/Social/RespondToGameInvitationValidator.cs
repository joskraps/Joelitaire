using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class RespondToGameInvitationValidator : AbstractValidator<RespondToGameInvitation>
{
    public RespondToGameInvitationValidator() => RuleFor(request => request.Owner).NotEmpty();
}
