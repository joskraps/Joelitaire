using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

internal static class AdminRoleCommand
{
    internal static async Task RunAsync(IConfiguration configuration, Guid accountId, bool grant, CancellationToken cancellation)
    {
        var configured = configuration.GetConnectionString("joelitaireAdminOperator");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException();

        var target = new SqlConnectionStringBuilder(configured);
        if (string.IsNullOrWhiteSpace(target.DataSource) || string.IsNullOrWhiteSpace(target.InitialCatalog))
            throw new InvalidOperationException();

        await using var connection = new SqlConnection(target.ConnectionString);
        await connection.OpenAsync(cancellation);
        await using var command = new SqlCommand("dbo.SetJoelitaireAdministrator", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };
        command.Parameters.Add("@UserId", SqlDbType.NVarChar, 450).Value = accountId.ToString("D");
        command.Parameters.Add("@Grant", SqlDbType.Bit).Value = grant;
        await command.ExecuteNonQueryAsync(cancellation);
    }

    internal static string DescribeFailure(Exception error) => error switch
    {
        SqlException { Number: 51001 or 2812 } => "Apply the administrator role migration before assigning membership.",
        SqlException { Number: 51002 } => "The target account must exist and have a confirmed email.",
        SqlException { Number: 51003 } => "Grant another administrator before revoking the last one.",
        SqlException { Number: 229 } => "The database identity cannot execute the administrator command.",
        InvalidOperationException or ArgumentException => "Set ConnectionStrings__joelitaireAdminOperator to an authorized connection with an explicit server and database.",
        _ => "The administrator command failed. Verify the operator credential and database access.",
    };
}
