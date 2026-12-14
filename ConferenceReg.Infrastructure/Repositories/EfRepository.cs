using System.Linq.Expressions;
using ConferenceReg.Domain;
using ConferenceReg.Domain.Repositories;
using ConferenceReg.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Infrastructure.Repositories;

internal sealed class EfRepository<T>(ConferenceRegDbContext db) : IRepository<T>
    where T : class, IAggregateRoot
{
    private readonly DbSet<T> _aggregates = db.Set<T>();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _aggregates.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default)
        => await _aggregates.ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        => await _aggregates.Where(predicate).ToListAsync(cancellationToken);

    public async Task AddAsync(T aggregate, CancellationToken cancellationToken = default)
    {
        _aggregates.Add(aggregate);
        await SaveAsync(cancellationToken);
    }

    public async Task UpdateAsync(T aggregate, CancellationToken cancellationToken = default)
    {
        if (db.Entry(aggregate).State == EntityState.Detached)
            throw new InvalidOperationException("Перед изменением загрузите агрегат в текущей области репозитория.");

        await SaveAsync(cancellationToken);
    }

    public async Task DeleteAsync(T aggregate, CancellationToken cancellationToken = default)
    {
        _aggregates.Remove(aggregate);
        await SaveAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new DataConflictException("Запись уже изменена. Получите её заново.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new DataConflictException("Операция нарушает связь между записями или ограничение уникальности.", ex);
        }
    }
}
