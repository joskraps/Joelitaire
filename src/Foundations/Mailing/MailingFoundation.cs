using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace Joelitaire.Foundations.Mailing;

public static class MailingFoundation
{
    public static void AddJoelitaireMail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MailOptions>()
            .Bind(configuration.GetSection("Mail"))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Host), "Mail:Host must be set.")
            .Validate(options => options.Port is >= 1 and <= 65535, "Mail:Port must be between 1 and 65535.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.From) && MailboxAddress.TryParse(options.From, out _),
                "Mail:From must be a valid mailbox address.")
            .ValidateOnStart();
        services.AddScoped<IEmailDelivery, SmtpMailService>();
    }

    public static string Layout(string title, string trustedHtml) =>
        $"<html><body><main><h1>{WebUtility.HtmlEncode(title)}</h1>{trustedHtml}</main></body></html>";
}
