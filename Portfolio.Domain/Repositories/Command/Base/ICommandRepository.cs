namespace Portfolio.Domain.Repositories.Command.Base;

/// <summary>
/// Defines common command repository operations for domain entities.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public interface ICommandRepository<T>
    where T : class
{
    Task<T> AddAsync(T entity, CancellationToken cancellationToken);

    Task UpdateAsync(T entity, CancellationToken cancellationToken);

    Task DeleteAsync(T entity, CancellationToken cancellationToken);
}
