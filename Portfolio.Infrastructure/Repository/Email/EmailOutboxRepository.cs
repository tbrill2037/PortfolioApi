using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Provides persistence operations for email outbox processing.
/// </summary>
public sealed class EmailOutboxRepository(ApplicationDbContext dbContext) : IEmailOutboxRepository
{
    public async Task AddAsync(EmailOutboxEntity entity, CancellationToken cancellationToken)
    {
        await dbContext.EmailOutboxes.AddAsync(entity, cancellationToken);
    }

    public async Task<List<EmailOutboxEntity>> ClaimPendingAsync(
        int batchSize,
        DateTime lockUntilUtc,
        CancellationToken cancellationToken
    )
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            var now = DateTime.UtcNow;

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var messages = await dbContext
                .EmailOutboxes.FromSqlInterpolated(
                    $@"
                SELECT *
                FROM ""EmailOutboxes""
                WHERE ""ProcessedUtc"" IS NULL
                AND (
                    ""ProcessingLockUntilUtc"" IS NULL
                    OR ""ProcessingLockUntilUtc"" < {now}
                )
                ORDER BY ""CreatedUtc""
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED"
                )
                .ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                message.ProcessingLockUntilUtc = lockUntilUtc;
                message.ProcessingLockToken = Guid.NewGuid();
                message.ProcessingUtc = now;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return messages;
        });
    }

    public async Task<bool> MarkPublishedAsync(Guid outboxId, Guid lockToken, CancellationToken cancellationToken)
    {
        var rows = await dbContext
            .EmailOutboxes.Where(x => x.Id == outboxId)
            .Where(x => x.ProcessingLockToken == lockToken)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.ProcessedUtc, DateTime.UtcNow)
                        .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null)
                        .SetProperty(x => x.ProcessingLockToken, (Guid?)null),
                cancellationToken
            );

        return rows == 1;
    }

    public async Task<bool> ReleaseProcessingLockAsync(
        Guid outboxId,
        Guid lockToken,
        CancellationToken cancellationToken
    )
    {
        var rows = await dbContext
            .EmailOutboxes.Where(x => x.Id == outboxId)
            .Where(x => x.ProcessingLockToken == lockToken)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null)
                        .SetProperty(x => x.ProcessingLockToken, (Guid?)null),
                cancellationToken
            );

        return rows == 1;
    }

    public async Task<bool> MarkFailedAsync(
        Guid outboxId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken
    )
    {
        var rows = await dbContext
            .EmailOutboxes.Where(x => x.Id == outboxId)
            .Where(x => x.ProcessingLockToken == lockToken)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.ErrorMessage, errorMessage)
                        .SetProperty(x => x.ProcessedUtc, DateTime.UtcNow)
                        .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null)
                        .SetProperty(x => x.ProcessingLockToken, (Guid?)null),
                cancellationToken
            );

        return rows == 1;
    }

    public async Task<bool> IncrementRetryAsync(
        Guid outboxId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken
    )
    {
        var rows = await dbContext
            .EmailOutboxes.Where(x => x.Id == outboxId)
            .Where(x => x.ProcessingLockToken == lockToken)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(x => x.RetryCount, x => x.RetryCount + 1)
                        .SetProperty(x => x.ErrorMessage, errorMessage)
                        .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null)
                        .SetProperty(x => x.ProcessingLockToken, (Guid?)null),
                cancellationToken
            );

        return rows == 1;
    }
}
