using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal sealed class AccountDb(DbContextOptions<AccountDb> options)
    : IdentityUserContext<IdentityUser>(options);
