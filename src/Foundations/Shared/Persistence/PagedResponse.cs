namespace Joelitaire.Foundations.Shared;

public sealed record PagedResponse<T>(T[] Items, bool HasMore) : IPagedResponse;
