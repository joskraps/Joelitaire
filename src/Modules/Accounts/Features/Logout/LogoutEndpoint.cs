using Joelitaire.Foundations.Security;

namespace Joelitaire.Modules.Accounts;

internal static class LogoutEndpoint
{
    internal static IResult Handle(PlayerSession session, HttpContext context)
    {
        session.End(context);
        return TypedResults.NoContent();
    }
}
