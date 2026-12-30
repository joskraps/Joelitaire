using FluentValidation;
using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record ReadAdminUsers(string? Search, int Page) : IQuery<AdminUserPage>;

public sealed record AdminUserSummary(string Id, string Username, bool EmailConfirmed);
public sealed record AdminUserPage(AdminUserSummary[] Users, bool HasNext);

public sealed class ReadAdminUsersValidator : AbstractValidator<ReadAdminUsers>
{
    public ReadAdminUsersValidator()
    {
        RuleFor(query => query.Search).MaximumLength(256);
        RuleFor(query => query.Page).InclusiveBetween(1, 10_000);
    }
}
