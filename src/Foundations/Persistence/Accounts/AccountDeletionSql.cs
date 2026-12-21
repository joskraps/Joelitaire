using System.Data.Common;

namespace Joelitaire.Foundations.Persistence;

public static class AccountDeletionSql
{
    public const string AnonymousPrefix = "deleted:";

    public static DbCommand Create(DbTransaction transaction, string sql, string player, string replacement, DateTimeOffset now)
    {
        var command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        Add("@player", player);
        Add("@replacement", replacement);
        Add("@now", now);
        return command;

        void Add(string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
    }
}
