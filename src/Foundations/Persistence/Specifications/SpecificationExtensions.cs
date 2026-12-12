namespace Joelitaire.Foundations.Persistence;

public static class SpecificationExtensions
{
    public static IQueryable<T> Matching<T>(this IQueryable<T> query, ISpecification<T> specification) =>
        query.Where(specification.Criteria);
}
