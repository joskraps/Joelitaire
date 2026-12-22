using System.Text.Encodings.Web;
using Joelitaire.Foundations.Mailing;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

internal sealed class EmailConfirmationSender(EmailConfirmationSettings settings, IEmailDelivery mail,
    UserManager<IdentityUser> users, ILogger<EmailConfirmationSender> logger)
{
    internal async Task<bool> SendAsync(IdentityUser user, CancellationToken cancellation)
    {
        if (settings.Origin is null || user.Email is null || user.EmailConfirmed)
            return false;

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var query = QueryString.Create(new Dictionary<string, string?> { ["user"] = user.Id, ["token"] = token });
        var link = HtmlEncoder.Default.Encode(settings.Origin.GetLeftPart(UriPartial.Authority) + "/#confirm-email" + query);
        try
        {
            await mail.DeliverAsync(new MailMessage(user.Email, "Confirm your Joelitaire email",
                $"<p>Confirm your email to use your Joelitaire account.</p><p><a href=\"{link}\">Confirm email</a></p>"),
                cancellation);
            return true;
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            logger.LogWarning("Could not send account confirmation for {AccountId} ({ErrorType})", user.Id, error.GetType().Name);
            return false;
        }
    }
}
