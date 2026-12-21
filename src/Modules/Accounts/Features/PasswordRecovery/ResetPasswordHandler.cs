using Mediator;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

public sealed class ResetPasswordHandler(UserManager<IdentityUser> users) : ICommandHandler<ResetPassword, bool>
{
    public async ValueTask<bool> Handle(ResetPassword command, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var user = await users.FindByIdAsync(command.User!).ConfigureAwait(false);
        if (user is not { EmailConfirmed: true, Email: not null } ||
            !await users.HasPasswordAsync(user).ConfigureAwait(false))
            return false;

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        var result = await users.ResetPasswordAsync(user, command.Token!, command.NewPassword!).ConfigureAwait(false);
        return result.Succeeded;
    }
}
