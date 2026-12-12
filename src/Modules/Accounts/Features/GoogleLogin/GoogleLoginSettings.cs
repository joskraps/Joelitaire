namespace Joelitaire.Modules.Accounts;

internal sealed record GoogleLoginSettings(Uri? Origin)
{
    internal const string Provider = "Google";
    internal const string VerifiedEmailClaim = "joelitaire:google_verified_email";
    internal const string TemporaryScheme = "Joelitaire.Google.External";
    internal const string CallbackPath = "/api/account/google/callback";
    internal const string CompletePage = "/#google/complete";
    internal const string FailedPage = "/#google/error";
    internal const string LinkOwnerKey = "linkOwner";

    internal bool IsAvailable(HttpRequest request) =>
        Origin is not null && Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var requestOrigin) &&
        Origin.GetLeftPart(UriPartial.Authority) == requestOrigin.GetLeftPart(UriPartial.Authority);
}
