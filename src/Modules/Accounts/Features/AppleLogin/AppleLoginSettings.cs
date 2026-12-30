namespace Joelitaire.Modules.Accounts;

internal sealed record AppleLoginSettings(Uri? Origin, string? ClientId, string? TeamId, string? KeyId, string? PrivateKey,
    string KeysEndpoint, string RevocationEndpoint)
    : SubjectLoginSettings(Origin, Provider, TemporaryScheme, "apple")
{
    internal const string Provider = "Apple";
    internal const string TemporaryScheme = "Joelitaire.Apple.External";
    internal const string CallbackPath = "/api/account/apple/callback";
    internal const string FailedPage = "/#apple/error";
    internal const string Issuer = "https://appleid.apple.com";

    public override string ToString() => $"Apple sign-in origin: {Origin}";
}
