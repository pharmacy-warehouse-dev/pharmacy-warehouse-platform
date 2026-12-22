using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Npgsql;

namespace pharmacy_warehouse_Infrastructure.Persistence;
public sealed class UnitOfWork : ICancellableUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UnitOfWork> _logger;

    public UnitOfWork(
        ApplicationDbContext context,
        IRefreshTokenRepository refreshTokens,
        ILogger<UnitOfWork> logger)
    {
        _context = context;
        RefreshTokens = refreshTokens;
        _logger = logger;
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
            var entities = string.Join(
                ", ",
                exception.Entries.Select(entry => $"{entry.Metadata.ClrType.Name} ({entry.State})"));

            _logger.LogWarning(
                exception,
                "Database concurrency conflict while saving entities: {Entities}.",
                entities);

            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_PrescriptionResponses_PrescriptionRequestId_PharmacyId"
            })
        {
            throw new DuplicatePrescriptionOfferException(exception);
        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
