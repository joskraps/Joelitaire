using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Joelitaire.Foundations.Mailing;

public static class MailingFoundation
{
    public static void AddJoelitaireMail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MailOptions>().Bind(configuration.GetSection("Mail"));
        services.AddScoped<IEmailDelivery, SmtpMailService>();
    }

    public static string Layout(string title, string trustedHtml) =>
        $"<html><body><main><h1>{WebUtility.HtmlEncode(title)}</h1>{trustedHtml}</main></body></html>";
}
