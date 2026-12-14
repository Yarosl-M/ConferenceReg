using System.Linq.Expressions;

namespace ConferenceReg.Domain.Repositories;

public interface IRepository<T> where T : class, IAggregateRoot
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task AddAsync(T aggregate, CancellationToken cancellationToken = default);
    /// <summary>Сохраняет изменения агрегата, загруженного или добавленного в текущей области репозитория.</summary>
    Task UpdateAsync(T aggregate, CancellationToken cancellationToken = default);
    Task DeleteAsync(T aggregate, CancellationToken cancellationToken = default);
}
