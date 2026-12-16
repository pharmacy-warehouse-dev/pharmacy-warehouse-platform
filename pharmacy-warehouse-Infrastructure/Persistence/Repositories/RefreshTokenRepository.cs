using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext context)
        : base(context)
    {
    }

    public Task<RefreshToken?> GetByTokenAsync(string token)
    {
        return FirstOrDefaultAsync(refreshToken => refreshToken.Token == token);
    }
}
