using System.Linq.Expressions;

namespace Pharmacy_Warehouse_Application.Interfaces;

/// <summary>
/// Cancellation-aware extension of the stable main repository contract.
/// </summary>
public interface ICancellableRepository<T> : IRepository<T>
    where T : class
{
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken);

    Task<T?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken);

    Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken);

    Task AddAsync(
        T entity,
        CancellationToken cancellationToken);
}