using System.Data;
using Microsoft.Data.SqlClient;

internal static class MigrationLock
{
    internal static async Task AcquireAsync(SqlConnection connection, CancellationToken cancellation)
    {
        using var command = new SqlCommand("sys.sp_getapplock", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 65,
        };
        command.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = "Joelitaire.DbMigrator";
        command.Parameters.Add("@LockMode", SqlDbType.NVarChar, 32).Value = "Exclusive";
        command.Parameters.Add("@LockOwner", SqlDbType.NVarChar, 32).Value = "Session";
        command.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = 60_000;
        var result = command.Parameters.Add("@ReturnCode", SqlDbType.Int);
        result.Direction = ParameterDirection.ReturnValue;
        await command.ExecuteNonQueryAsync(cancellation);
        if (result.Value is not int code || code < 0)
            throw new InvalidOperationException($"Could not obtain the Joelitaire SQL Server migration lock ({result.Value}).");
    }
}
