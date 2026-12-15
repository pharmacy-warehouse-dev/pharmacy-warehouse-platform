using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces
{
    public interface IUnitOfWork
    {
        IRepository<User> Users { get; }

        IRefreshTokenRepository RefreshTokens { get; }

        Task<int> SaveChangesAsync();
    }
}
