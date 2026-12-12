namespace Joelitaire.Foundations.Shared;

public sealed record AuditMetadata(string Action, string? ActorId, string? TraceId);
