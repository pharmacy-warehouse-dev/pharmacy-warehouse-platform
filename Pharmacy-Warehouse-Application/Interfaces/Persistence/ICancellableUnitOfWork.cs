using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface ICancellableUnitOfWork : IUnitOfWork
    {
        Task<T> ExecuteInTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    Func<T, bool> shouldCommit,
    CancellationToken cancellationToken = default);
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
        Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
        Task<T> ExecuteInSerializableTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    Func<T, bool> shouldCommit,
    CancellationToken cancellationToken = default);
    }
}
