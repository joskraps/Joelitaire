using System.Diagnostics;
using System.Security.Claims;
using Joelitaire.Foundations.Core;
using Joelitaire.Foundations.Shared;

namespace Joelitaire.Foundations.Web;

internal sealed class HttpRequestContext(IHttpContextAccessor context) : IRequestContext
{
    public string? PlayerId => context.HttpContext?.User.FindFirstValue(PlayerClaims.Subject);
    public string? TraceId => Activity.Current?.TraceId.ToString() ?? context.HttpContext?.TraceIdentifier;
}
