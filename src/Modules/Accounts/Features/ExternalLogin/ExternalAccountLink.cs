using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal static class ExternalAccountLink
{
    internal static async Task<bool> AddAsync(UserManager<IdentityUser> users, IdentityUser user, string provider, string subject)
    {
        if ((await users.GetLoginsAsync(user)).Any(login => login.LoginProvider == provider))
            return false;

        try
        {
            return (await users.AddLoginAsync(user, Describe(provider, subject))).Succeeded;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    internal static Task<IdentityUser?> CreateAsync(UserManager<IdentityUser> users, AccountDb db, string provider,
        string subject, string username, string? email, CancellationToken cancellation, Func<IdentityUser, Task<bool>>? complete = null) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync<IdentityUser?>(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var user = new IdentityUser(username) { Email = email };
            if (!(await users.CreateAsync(user)).Succeeded || !(await users.AddLoginAsync(user, Describe(provider, subject))).Succeeded)
                return null;
            if (complete is not null && !await complete(user)) return null;
            await transaction.CommitAsync(cancellation);
            return user;
        });

    private static UserLoginInfo Describe(string provider, string subject) => new(provider, subject, provider);
}
