using System.Data;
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
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_CartItems_CartId_WarehouseItemId"
                    or "IX_Carts_BranchId"
                    or "IX_Carts_PharmacyId_NoBranch"
            })
        {
            // A concurrent cart write won the race; the caller
            // answers 409 instead of a server error.
            throw new ConcurrencyConflictException(exception);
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
    public Task<T> ExecuteInTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    Func<T, bool> shouldCommit,
    CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, shouldCommit, IsolationLevel.ReadCommitted, cancellationToken);

    public Task<T> ExecuteInSerializableTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    Func<T, bool> shouldCommit,
    CancellationToken cancellationToken = default) =>
        ExecuteInTransactionAsync(operation, shouldCommit, IsolationLevel.Serializable, cancellationToken);

    private async Task<T> ExecuteInTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    Func<T, bool> shouldCommit,
    IsolationLevel isolationLevel,
    CancellationToken cancellationToken)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);

        try
        {
            var result = await operation(cancellationToken);

            if (!shouldCommit(result))
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return result;
            }

            await transaction.CommitAsync(cancellationToken);

            return result;
        }
        catch (Exception exception)
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                _logger.LogError(
                    rollbackException,
                    "Failed to rollback database transaction.");
            }

            if (IsSerializationFailure(exception))
                throw new ConcurrencyConflictException(exception);

            throw;
        }
    }

    private static bool IsSerializationFailure(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
                return true;
        }

        return false;
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
