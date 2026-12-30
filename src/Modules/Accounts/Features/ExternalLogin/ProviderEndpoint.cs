namespace Joelitaire.Modules.Accounts;

internal static class ProviderEndpoint
{
    internal static string Read(IConfigurationSection provider, string key, string defaultUrl)
    {
        var configured = provider[key];
        if (configured is null)
            return defaultUrl;

        var expected = new Uri(defaultUrl);
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps || !endpoint.IsDefaultPort ||
            !string.Equals(endpoint.IdnHost, expected.IdnHost, StringComparison.OrdinalIgnoreCase) ||
            endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
        {
            throw new InvalidOperationException($"{provider.Path}:{key} must be an HTTPS URL on {expected.Host} without credentials, query, or fragment.");
        }

        return endpoint.AbsoluteUri;
    }
}
