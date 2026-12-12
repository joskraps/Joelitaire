using Xunit;

namespace Joelitaire.Integration.Tests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Joelitaire API";
}
