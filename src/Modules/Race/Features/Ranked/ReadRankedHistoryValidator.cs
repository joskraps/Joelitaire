using FluentValidation;

namespace Joelitaire.Modules.Race;

public sealed class ReadRankedHistoryValidator : AbstractValidator<ReadRankedHistory>
{
    public ReadRankedHistoryValidator() => RuleFor(query => query.Page).InclusiveBetween(1, 100000);
}
