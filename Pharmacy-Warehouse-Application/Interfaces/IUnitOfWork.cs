namespace Pharmacy_Warehouse_Application.Interfaces;

public interface IUnitOfWork
{
    IRefreshTokenRepository RefreshTokens { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}