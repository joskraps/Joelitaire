using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public static class AdminMembership
{
    public const string RoleId = "joelitaire-administrator";

    internal static Task<bool> IsAdministratorAsync(AccountDb db, string userId, CancellationToken cancellation) =>
        db.UserRoles.AnyAsync(role => role.UserId == userId && role.RoleId == RoleId, cancellation);
}
