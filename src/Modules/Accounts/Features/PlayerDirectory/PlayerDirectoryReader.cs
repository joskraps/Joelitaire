using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class PlayerDirectoryReader(UserManager<IdentityUser> users)
{
    public Task<PlayerDirectoryEntry?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        var normalizedUsername = users.NormalizeName(username);
        return users.Users.AsNoTracking().Where(user => user.NormalizedUserName == normalizedUsername)
            .Select(user => new PlayerDirectoryEntry(user.Id, user.UserName)).SingleOrDefaultAsync(cancellationToken);
    }

    public Task<string?> FindIdAsync(string id, CancellationToken cancellationToken) =>
        users.Users.AsNoTracking().Where(user => user.Id == id).Select(user => user.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, string?>> ReadUsernamesAsync(string[] ids, CancellationToken cancellationToken) =>
        await users.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.UserName, cancellationToken).ConfigureAwait(false);
}
