using Xunit;

namespace Joelitaire.Integration.Tests;

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JOELITAIRE_SQL_TEST_CONNECTION")))
            Skip = "Set JOELITAIRE_SQL_TEST_CONNECTION to run API integration tests.";
    }
}
