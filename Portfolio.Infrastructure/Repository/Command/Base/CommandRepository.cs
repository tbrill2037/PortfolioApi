using Portfolio.Domain.Repositories.Command.Base;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Command.Base;

/// <summary>
/// Provides generic command operations for entity persistence.
/// </summary>
public class CommandRepository<T>(ApplicationDbContext context) : ICommandRepository<T>
    where T : class
{
    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken)
    {
        await context.Set<T>().AddAsync(entity, cancellationToken);

        return entity;
    }

    public Task UpdateAsync(T entity, CancellationToken cancellationToken)
    {
        context.Set<T>().Update(entity);

        return Task.CompletedTask;
    }

    public Task DeleteAsync(T entity, CancellationToken cancellationToken)
    {
        context.Set<T>().Remove(entity);

        return Task.CompletedTask;
    }
}
