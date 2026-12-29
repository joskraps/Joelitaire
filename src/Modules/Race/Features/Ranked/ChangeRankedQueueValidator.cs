using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class ChangeRankedQueueValidator : AbstractValidator<ChangeRankedQueue>
{
    public ChangeRankedQueueValidator()
    {
        RuleFor(request => request.Action).Must(action => action is "join" or "leave" or "accept" or "decline");
        RuleFor(request => request.OfferId).Must(id => id.HasValue && id != Guid.Empty)
            .When(request => request.Action is "accept" or "decline");
    }
}
