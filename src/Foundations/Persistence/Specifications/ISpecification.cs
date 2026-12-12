using System.Linq.Expressions;

namespace Joelitaire.Foundations.Persistence;

public interface ISpecification<T>
{
    Expression<Func<T, bool>> Criteria { get; }
}
