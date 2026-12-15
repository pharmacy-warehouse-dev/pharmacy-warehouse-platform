using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces
{
    public interface IRefreshTokenRepository : IRepository<RefreshToken>
    {
        Task<RefreshToken?> GetByTokenAsync(string token);
    }
}
