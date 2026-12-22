using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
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

        Task<int> CountAsync(IQueryable<T> query, CancellationToken cancellationToken);

        Task<IReadOnlyList<TResult>> ToListAsync<TResult>(IQueryable<TResult> query, CancellationToken cancellationToken);

        Task AddAsync(
            T entity,
            CancellationToken cancellationToken);
    }
}
