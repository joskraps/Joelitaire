using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class RequestFriendshipValidator : AbstractValidator<RequestFriendship>
{
    public RequestFriendshipValidator() => RuleFor(request => request.Owner).NotEmpty();
}
