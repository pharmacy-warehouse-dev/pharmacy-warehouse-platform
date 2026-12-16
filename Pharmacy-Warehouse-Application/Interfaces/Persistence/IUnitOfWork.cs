namespace Pharmacy_Warehouse_Application.Interfaces.Persistence;

public interface IUnitOfWork
{
    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync();
}
