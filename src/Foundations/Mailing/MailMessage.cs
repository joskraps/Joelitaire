namespace Joelitaire.Foundations.Mailing;

public sealed record MailMessage(string To, string Subject, string Html);
