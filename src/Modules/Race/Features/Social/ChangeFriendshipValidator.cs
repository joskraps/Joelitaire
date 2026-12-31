using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class ChangeFriendshipValidator : AbstractValidator<ChangeFriendship>
{
    public ChangeFriendshipValidator() => RuleFor(request => request.Owner).NotEmpty();
}
