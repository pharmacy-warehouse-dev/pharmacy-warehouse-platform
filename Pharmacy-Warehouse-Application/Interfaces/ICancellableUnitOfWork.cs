namespace Pharmacy_Warehouse_Application.Interfaces;

/// <summary>
/// Cancellation-aware extension of the stable main unit-of-work contract.
/// </summary>
public interface ICancellableUnitOfWork : IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}