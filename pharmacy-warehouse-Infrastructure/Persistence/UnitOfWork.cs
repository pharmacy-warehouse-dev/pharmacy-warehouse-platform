using Pharmacy_Warehouse_Application.Interfaces.Persistence;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context,IRefreshTokenRepository refreshTokens)
    {
        _context = context;
        RefreshTokens = refreshTokens;
    }

    public IRefreshTokenRepository RefreshTokens { get; }

    public Task<int> SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
    public void Dispose()
    {
        _context.Dispose();
    }
}
