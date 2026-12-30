namespace Joelitaire.Modules.Accounts;

internal sealed record AmazonLoginSettings(Uri? Origin, string TokenInfoEndpoint) : SubjectLoginSettings(Origin, Provider, TemporaryScheme, "amazon")
{
    internal const string Provider = "Amazon";
    internal const string TemporaryScheme = "Joelitaire.Amazon.External";
    internal const string CallbackPath = "/api/account/amazon/callback";
    internal const string FailedPage = "/#amazon/error";
}
