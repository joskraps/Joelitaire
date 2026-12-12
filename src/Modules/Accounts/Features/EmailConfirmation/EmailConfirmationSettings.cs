namespace Joelitaire.Modules.Accounts;

internal sealed record EmailConfirmationSettings(Uri? Origin)
{
    internal bool Required => Origin is not null;

    internal static EmailConfirmationSettings Read(IConfiguration config)
    {
        var value = config["Accounts:EmailConfirmation:Origin"];
        if (string.IsNullOrWhiteSpace(value))
            return new((Uri?)null);

        if (!Uri.TryCreate(value, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps ||
            origin.PathAndQuery != "/" || origin.Fragment.Length != 0 || origin.UserInfo.Length != 0 ||
            string.IsNullOrWhiteSpace(config["Mail:Host"]))
            throw new InvalidOperationException("Email confirmation requires an HTTPS app origin and Mail:Host.");

        return new(origin);
    }
}
