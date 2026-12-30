using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class ReadAdminUsersHandler(AccountDb db, ILookupNormalizer normalizer)
    : IQueryHandler<ReadAdminUsers, AdminUserPage>
{
    public async ValueTask<AdminUserPage> Handle(ReadAdminUsers query, CancellationToken cancellationToken)
    {
        const int pageSize = 25;
        var users = db.Users.AsNoTracking();
        if (query.Search?.Trim() is { Length: > 0 } search)
        {
            var name = normalizer.NormalizeName(search)!;
            var email = normalizer.NormalizeEmail(search);
            users = users.Where(user => user.NormalizedUserName!.StartsWith(name) || user.NormalizedEmail == email);
        }

        var rows = await users.OrderBy(user => user.NormalizedUserName).ThenBy(user => user.Id)
            .Skip((query.Page - 1) * pageSize).Take(pageSize + 1)
            .Select(user => new AdminUserSummary(user.Id, user.UserName!, user.EmailConfirmed))
            .ToArrayAsync(cancellationToken).ConfigureAwait(false);
        return rows.Length > pageSize ? new(rows[..pageSize], true) : new(rows, false);
    }
}
