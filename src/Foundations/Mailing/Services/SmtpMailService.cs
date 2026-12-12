using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Joelitaire.Foundations.Mailing;

internal sealed class SmtpMailService(IOptions<MailOptions> configuration) : IMailService
{
    public async Task SendAsync(MailMessage message, CancellationToken cancellation = default)
    {
        var options = configuration.Value;
        var email = new MimeMessage { Subject = message.Subject, Body = new TextPart("html") { Text = message.Html } };
        email.From.Add(MailboxAddress.Parse(options.From));
        email.To.Add(MailboxAddress.Parse(message.To));

        using var client = new SmtpClient();
        await client.ConnectAsync(options.Host, options.Port,
            options.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellation);
        if (!string.IsNullOrEmpty(options.Username))
            await client.AuthenticateAsync(options.Username, options.Password ?? throw new InvalidOperationException("Set the SMTP password."), cancellation);

        await client.SendAsync(email, cancellation);
        await client.DisconnectAsync(true, cancellation);
    }
}
