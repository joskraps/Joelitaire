namespace Joelitaire.Modules.Accounts;

internal abstract record SubjectLoginSettings(Uri? Origin, string ProviderName, string Scheme, string Slug)
{
    internal string CompletePageUrl => $"/#{Slug}/complete";
    internal string ReauthPageUrl => $"/#{Slug}/reauth";

    internal bool IsAvailable(HttpRequest request) =>
        Origin is not null && Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var requestOrigin) &&
        Origin.GetLeftPart(UriPartial.Authority) == requestOrigin.GetLeftPart(UriPartial.Authority);
}
