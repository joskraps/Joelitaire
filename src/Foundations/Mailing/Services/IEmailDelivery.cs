namespace Joelitaire.Foundations.Mailing;

/// <summary>Delivers a composed HTML email through the configured transport.</summary>
public interface IEmailDelivery
{
    Task DeliverAsync(MailMessage email, CancellationToken cancellationToken);
}
