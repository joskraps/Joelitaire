using Joelitaire.Foundations.Persistence;
using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Joelitaire.Modules.Accounts;

public sealed class DeleteAccountHandler(AccountDb db, UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn, IEnumerable<IAccountDataDeletion> data, TimeProvider time, AppleTokens appleTokens)
    : ICommandHandler<DeleteAccount, DeleteAccountResult>
{
    public async ValueTask<DeleteAccountResult> Handle(DeleteAccount command, CancellationToken cancellation)
    {
        var user = await users.FindByIdAsync(command.Player).ConfigureAwait(false);
        if (user is null)
            return new(DeleteAccountStatus.Unauthorized);

        if (await AdminMembership.IsAdministratorAsync(db, user.Id, cancellation).ConfigureAwait(false))
            return new(DeleteAccountStatus.Conflict);

        if (await users.HasPasswordAsync(user).ConfigureAwait(false))
        {
            if (command.Password is not { Length: >= 12 and <= 128 } ||
                !(await signIn.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true).ConfigureAwait(false)).Succeeded)
                return new(DeleteAccountStatus.InvalidPassword);
        }
        else if (!command.RecentSignIn)
            return new(DeleteAccountStatus.RecentSignInRequired);

        await appleTokens.RevokeAsync(users, user, cancellation).ConfigureAwait(false);
        var replacement = AccountDeletionSql.AnonymousPrefix + Guid.NewGuid().ToString("N");
        var now = time.GetUtcNow();
        var affected = new HashSet<string>(StringComparer.Ordinal);
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation).ConfigureAwait(false);
            var current = await users.FindByIdAsync(command.Player).ConfigureAwait(false);
            // If the commit succeeded but its acknowledgment was lost, the retry is complete.
            if (current is null)
                return new DeleteAccountResult(DeleteAccountStatus.Deleted, [.. affected]);

            foreach (var participant in data)
                affected.UnionWith(await participant.DeleteAsync(transaction.GetDbTransaction(), command.Player, replacement,
                    now, cancellation).ConfigureAwait(false));
            if (!(await users.DeleteAsync(current).ConfigureAwait(false)).Succeeded)
                return new(DeleteAccountStatus.Conflict);

            await transaction.CommitAsync(cancellation).ConfigureAwait(false);
            return new(DeleteAccountStatus.Deleted, [.. affected]);
        }).ConfigureAwait(false);
    }
}
