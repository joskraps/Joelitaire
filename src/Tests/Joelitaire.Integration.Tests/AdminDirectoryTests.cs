using System.Data;
using System.Net;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class AdminDirectoryTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Grant_and_revoke_apply_to_an_existing_session_and_protect_the_last_administrator()
    {
        using var anonymous = fixture.CreatePlayerClient();
        using var admin = fixture.CreatePlayerClient();
        using var backup = fixture.CreatePlayerClient();
        using var player = fixture.CreatePlayerClient();
        var prefix = "directory_" + Guid.NewGuid().ToString("N")[..10];
        await admin.RegisterAsync(prefix + "_admin");
        await backup.RegisterAsync(prefix + "_backup");
        await player.RegisterAsync(prefix + "_player");

        var adminId = await IdAsync(admin);
        var backupId = await IdAsync(backup);
        var playerId = await IdAsync(player);
        var cfg = new ConfigurationManager { ["ConnectionStrings:joelitaireAdminOperator"] = fixture.ConnectionString };
        await anonymous.GetAsync("/api/admin/users/").StatusAsync(HttpStatusCode.Unauthorized);
        await admin.GetAsync("/api/admin/access").StatusAsync(HttpStatusCode.Forbidden);
        await player.GetAsync($"/api/admin/users/{playerId}").StatusAsync(HttpStatusCode.Forbidden);
        var unconfirmed = await Assert.ThrowsAsync<SqlException>(() => AdminRoleCommand.RunAsync(cfg, adminId, true, default));
        Assert.Equal(51002, unconfirmed.Number);

        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await ConfirmAsync(sql, adminId, prefix + "_admin@example.test");
        await ConfirmAsync(sql, backupId, prefix + "_backup@example.test");

        await AdminRoleCommand.RunAsync(cfg, adminId, true, default);
        await AdminRoleCommand.RunAsync(cfg, adminId, true, default);
        var permissions = (await (await admin.GetAsync("/api/admin/access")).JsonAsync()).GetProperty("permissions");
        Assert.Contains(permissions.EnumerateArray(), permission => permission.GetString() == "admin.users.read");
        await player.GetAsync("/api/admin/users/").StatusAsync(HttpStatusCode.Forbidden);

        using (var directory = await admin.GetAsync($"/api/admin/users/?search={prefix}"))
        {
            Assert.Equal(HttpStatusCode.OK, directory.StatusCode);
            Assert.True(directory.Headers.CacheControl?.NoStore);
            var body = await directory.JsonAsync();
            Assert.Equal(3, body.GetProperty("users").GetArrayLength());
            Assert.False(body.GetProperty("hasNext").GetBoolean());
            Assert.False(body.GetProperty("users")[0].TryGetProperty("email", out _));
        }
        var exact = await (await admin.GetAsync($"/api/admin/users/?search={prefix}_admin%40example.test")).JsonAsync();
        Assert.Equal(adminId.ToString(), exact.GetProperty("users")[0].GetProperty("id").GetString());
        var partial = await (await admin.GetAsync("/api/admin/users/?search=example.test")).JsonAsync();
        Assert.Empty(partial.GetProperty("users").EnumerateArray());
        await admin.GetAsync("/api/admin/users/?page=0").StatusAsync(HttpStatusCode.BadRequest);
        await admin.GetAsync($"/api/admin/users/{Guid.NewGuid()}").StatusAsync(HttpStatusCode.NotFound);

        var detail = await (await admin.GetAsync($"/api/admin/users/{adminId}")).JsonAsync();
        Assert.Equal(prefix + "_admin@example.test", detail.GetProperty("email").GetString());
        Assert.True(detail.GetProperty("emailConfirmed").GetBoolean());
        Assert.Empty(detail.GetProperty("providers").EnumerateArray());
        Assert.Equal(new[] { "id", "username", "email", "emailConfirmed", "providers" }, detail.EnumerateObject().Select(field => field.Name));

        var last = await Assert.ThrowsAsync<SqlException>(() => AdminRoleCommand.RunAsync(cfg, adminId, false, default));
        Assert.Equal(51003, last.Number);
        await AdminRoleCommand.RunAsync(cfg, backupId, true, default);
        await AdminRoleCommand.RunAsync(cfg, adminId, false, default);
        await admin.GetAsync("/api/admin/access").StatusAsync(HttpStatusCode.Forbidden);
        await admin.GetAsync("/api/admin/users/").StatusAsync(HttpStatusCode.Forbidden);
        await admin.GetAsync($"/api/admin/users/{adminId}").StatusAsync(HttpStatusCode.Forbidden);
        await admin.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await backup.GetAsync("/api/admin/users/").StatusAsync(HttpStatusCode.OK);

        await using var log = sql.CreateCommand();
        log.CommandText = "SELECT Granted FROM dbo.AdminRoleChanges WHERE UserId = @id ORDER BY Id";
        log.Parameters.Add("@id", SqlDbType.NVarChar, 450).Value = adminId.ToString();
        await using var rows = await log.ExecuteReaderAsync();
        Assert.True(await rows.ReadAsync());
        Assert.True(rows.GetBoolean(0));
        Assert.True(await rows.ReadAsync());
        Assert.False(rows.GetBoolean(0));
        Assert.False(await rows.ReadAsync());
    }

    [SqlServerFact]
    public async Task Runtime_cannot_write_roles_or_execute_the_operator_procedure()
    {
        using var target = fixture.CreatePlayerClient();
        await target.RegisterAsync();
        var id = await IdAsync(target);
        await using var sql = new SqlConnection(fixture.ConnectionString);
        await sql.OpenAsync();
        await ConfirmAsync(sql, id, id + "@example.test");

        await using var command = sql.CreateCommand();
        await using var transaction = (SqlTransaction)await sql.BeginTransactionAsync();
        command.Transaction = transaction;
        command.CommandText = """
            CREATE USER [AdminTestRuntime] WITHOUT LOGIN;
            ALTER ROLE db_datareader ADD MEMBER [AdminTestRuntime];
            ALTER ROLE db_datawriter ADD MEMBER [AdminTestRuntime];
            ALTER ROLE JoelitaireApiRuntime ADD MEMBER [AdminTestRuntime];
            CREATE USER [AdminTestOperator] WITHOUT LOGIN;
            ALTER ROLE JoelitaireAdminOperator ADD MEMBER [AdminTestOperator];
            EXECUTE AS USER = 'AdminTestRuntime';
            """;
        await command.ExecuteNonQueryAsync();
        command.Parameters.Add("@id", SqlDbType.NVarChar, 450).Value = id.ToString();
        try
        {
            command.CommandText = "INSERT dbo.AspNetUserRoles (UserId, RoleId) VALUES (@id, N'joelitaire-administrator')";
            Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync())).Number);
            command.CommandText = "EXEC dbo.SetJoelitaireAdministrator @UserId = @id, @Grant = 1";
            Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync())).Number);
        }
        finally
        {
            command.CommandText = "REVERT";
            await command.ExecuteNonQueryAsync();
        }

        command.CommandText = "EXECUTE AS USER = 'AdminTestOperator'";
        await command.ExecuteNonQueryAsync();
        try
        {
            command.CommandText = "EXEC dbo.SetJoelitaireAdministrator @UserId = @id, @Grant = 1";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "SELECT Email FROM dbo.AspNetUsers WHERE Id = @id";
            Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => command.ExecuteScalarAsync())).Number);
        }
        finally
        {
            command.CommandText = "REVERT";
            await command.ExecuteNonQueryAsync();
        }

        command.CommandText = "SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId = @id AND RoleId = N'joelitaire-administrator'";
        Assert.Equal(1, (int)(await command.ExecuteScalarAsync())!);
        await transaction.RollbackAsync();
        await target.GetAsync("/api/admin/access").StatusAsync(HttpStatusCode.Forbidden);
    }

    private static async Task<Guid> IdAsync(HttpClient client) =>
        Guid.Parse((await (await client.GetAsync("/api/account/session")).JsonAsync()).GetProperty("id").GetString()!);

    private static async Task ConfirmAsync(SqlConnection sql, Guid id, string email)
    {
        await using var command = sql.CreateCommand();
        command.CommandText = "UPDATE dbo.AspNetUsers SET Email = @email, NormalizedEmail = UPPER(@email), EmailConfirmed = 1 WHERE Id = @id";
        command.Parameters.Add("@email", SqlDbType.NVarChar, 256).Value = email;
        command.Parameters.Add("@id", SqlDbType.NVarChar, 450).Value = id.ToString();
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }
}
