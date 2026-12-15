using Pharmacy_Warehouse_Application.Interfaces;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(
        ApplicationDbContext context,
        IRepository<User> users,
        IRefreshTokenRepository refreshTokens)
    {
        _context = context;
        Users = users;
        RefreshTokens = refreshTokens;
    }

    public IRepository<User> Users { get; }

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
