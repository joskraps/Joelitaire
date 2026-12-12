using Joelitaire.Foundations.Shared;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Foundations.Persistence;

public static class PaginationExtensions
{
    public static async Task<PagedResponse<T>> ReadPageAsync<T>(this IQueryable<T> query, int offset,
        int pageSize, CancellationToken cancellation)
    {
        var rows = await query.Skip(offset).Take(pageSize + 1).ToListAsync(cancellation);
        return new(rows.Take(pageSize).ToArray(), rows.Count > pageSize);
    }
}
