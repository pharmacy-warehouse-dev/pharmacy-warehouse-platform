using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories;

public class Repository<T> : ICancellableRepository<T>
    where T : class
{
    protected readonly DbSet<T> DbSet;

    public Repository(ApplicationDbContext context)
    {
        DbSet = context.Set<T>();
    }

    public Task<T?> GetByIdAsync(Guid id) =>
        GetByIdAsync(id, CancellationToken.None);

    public async Task<T?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await DbSet.FindAsync(
            new object?[] { id },
            cancellationToken);
    }

    public Task<IReadOnlyList<T>> GetAllAsync() =>
        GetAllAsync(CancellationToken.None);

    public async Task<IReadOnlyList<T>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await DbSet.ToListAsync(cancellationToken);
    }

    public Task AddAsync(T entity) =>
        AddAsync(entity, CancellationToken.None);

    public async Task AddAsync(
        T entity,
        CancellationToken cancellationToken)
    {
        await DbSet.AddAsync(entity, cancellationToken);
    }

    public void Update(T entity)
    {
        DbSet.Update(entity);
    }

    public void Delete(T entity)
    {
        DbSet.Remove(entity);
    }

    public Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate) =>
        FirstOrDefaultAsync(predicate, CancellationToken.None);

    public async Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken)
    {
        return await DbSet.FirstOrDefaultAsync(
            predicate,
            cancellationToken);
    }

    public Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate) =>
        AnyAsync(predicate, CancellationToken.None);

    public async Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken)
    {
        return await DbSet.AnyAsync(
            predicate,
            cancellationToken);
    }

    public Task<int> CountAsync(IQueryable<T> query, CancellationToken cancellationToken) => query.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<TResult>> ToListAsync<TResult>(IQueryable<TResult> query, CancellationToken cancellationToken) => await query.ToListAsync(cancellationToken);

    public IQueryable<T> Query()
    {
        return DbSet;
    }
}
