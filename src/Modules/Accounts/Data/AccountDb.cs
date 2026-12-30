using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

public sealed class AccountDb(DbContextOptions<AccountDb> options)
    : IdentityDbContext<IdentityUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<IdentityUser>().HasMany<IdentityUserRole<string>>().WithOne()
            .HasForeignKey(role => role.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
