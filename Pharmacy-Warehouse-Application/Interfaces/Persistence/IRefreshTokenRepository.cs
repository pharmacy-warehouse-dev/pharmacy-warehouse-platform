using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence;

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenAsync(string token);

    Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
