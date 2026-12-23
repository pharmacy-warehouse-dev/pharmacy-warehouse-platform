using Microsoft.EntityFrameworkCore;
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

    public async Task RevokeAllForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var activeTokens = await DbSet
            .Where(refreshToken => refreshToken.UserId == userId && !refreshToken.IsRevoked)
            .ToListAsync(cancellationToken);

        foreach (var refreshToken in activeTokens)
            refreshToken.IsRevoked = true;
    }
}
