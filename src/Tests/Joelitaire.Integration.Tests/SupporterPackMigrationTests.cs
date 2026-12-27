using Joelitaire.Migrations.SqlServer;
using Joelitaire.Modules.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class SupporterPackMigrationTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Migration_binds_the_grant_to_the_existing_account_and_deletion_removes_it()
    {
        var connection = new SqlConnectionStringBuilder(fixture.ConnectionString)
        {
            InitialCatalog = $"JoelitaireSupporterMigrationTest_{Guid.NewGuid():N}",
        };
        var configuration = new ConfigurationManager { ["ConnectionStrings:joelitaire"] = connection.ConnectionString };
        var services = new ServiceCollection();
        services.AddMigrationContexts(configuration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountDb>();
        var owner = new IdentityUser("joskraps2") { NormalizedUserName = "JOSKRAPS2" };
        var freePlayer = new IdentityUser("free_player") { NormalizedUserName = "FREE_PLAYER" };

        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261207213749_CreateAccounts");
            db.Users.AddRange(owner, freePlayer);
            await db.SaveChangesAsync();

            await migrator.MigrateAsync();
            await migrator.MigrateAsync();

            var grant = Assert.Single(await db.UserClaims.AsNoTracking().ToListAsync());
            Assert.Equal(owner.Id, grant.UserId);
            Assert.Equal("joelitaire:supporter_pack", grant.ClaimType);
            Assert.Equal("illustrated_decks", grant.ClaimValue);

            db.Users.Remove(owner);
            await db.SaveChangesAsync();
            db.Users.Add(new IdentityUser("joskraps2") { NormalizedUserName = "JOSKRAPS2" });
            await db.SaveChangesAsync();

            Assert.Empty(await db.UserClaims.AsNoTracking().ToListAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
