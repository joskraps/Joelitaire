using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class SendGameInvitationValidator : AbstractValidator<SendGameInvitation>
{
    public SendGameInvitationValidator() => RuleFor(request => request.Owner).NotEmpty();
}
