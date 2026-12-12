namespace Joelitaire.Foundations.Eventing;

internal sealed record InboxMessage(Guid Id, DateTimeOffset ProcessedAt);
