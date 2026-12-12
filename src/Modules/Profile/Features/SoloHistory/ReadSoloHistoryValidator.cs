using FluentValidation;

namespace Joelitaire.Modules.Profile;

public sealed class ReadSoloHistoryValidator : AbstractValidator<ReadSoloHistory>
{
    public ReadSoloHistoryValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / ReadSoloHistory.PageSize)
            .WithMessage("Invalid history page.");
    }
}
