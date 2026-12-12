namespace Joelitaire.Foundations.Core;

public interface IRequestContext
{
    string? PlayerId { get; }
    string? TraceId { get; }
}
