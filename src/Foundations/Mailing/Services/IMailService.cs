namespace Joelitaire.Foundations.Mailing;

public interface IMailService
{
    Task SendAsync(MailMessage message, CancellationToken cancellation = default);
}
