using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class RecordSocialPresenceValidator : AbstractValidator<RecordSocialPresence>
{
    public RecordSocialPresenceValidator() => RuleFor(request => request.Owner).NotEmpty();
}
