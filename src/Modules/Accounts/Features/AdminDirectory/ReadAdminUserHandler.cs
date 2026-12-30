using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class ReadAdminUserHandler(AccountDb db) : IQueryHandler<ReadAdminUser, AdminUserDetail?>
{
    public async ValueTask<AdminUserDetail?> Handle(ReadAdminUser query, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().Where(user => user.Id == query.Id)
            .Select(user => new { user.Id, user.UserName, user.Email, user.EmailConfirmed })
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (user is null)
            return null;

        var providers = await db.UserLogins.AsNoTracking().Where(login => login.UserId == query.Id)
            .Select(login => login.LoginProvider).Distinct().OrderBy(provider => provider)
            .ToArrayAsync(cancellationToken).ConfigureAwait(false);
        return new(user.Id, user.UserName!, user.Email, user.EmailConfirmed, providers);
    }
}
