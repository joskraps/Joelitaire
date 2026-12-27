using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class ReadSupporterPackHandler(AccountDb db) : IQueryHandler<ReadSupporterPack, bool>
{
    public async ValueTask<bool> Handle(ReadSupporterPack query, CancellationToken cancellationToken) =>
        await db.UserClaims.AnyAsync(claim => claim.UserId == query.PlayerId &&
            claim.ClaimType == ReadSupporterPack.ClaimType && claim.ClaimValue == ReadSupporterPack.ClaimValue,
            cancellationToken).ConfigureAwait(false);
}
