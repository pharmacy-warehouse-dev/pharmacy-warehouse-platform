using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;

namespace pharmacy_warehouse_Infrastructure.Persistence;
public sealed class UnitOfWork : ICancellableUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(
        ApplicationDbContext context,
        IRefreshTokenRepository refreshTokens)
    {
        _context = context;
        RefreshTokens = refreshTokens;
    }

    public IRefreshTokenRepository RefreshTokens { get; }

    public Task<int> SaveChangesAsync() =>
        SaveChangesAsync(CancellationToken.None);

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}