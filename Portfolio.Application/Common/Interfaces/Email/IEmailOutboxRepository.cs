using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for email outbox messages.
/// </summary>
public interface IEmailOutboxRepository
{
    Task AddAsync(EmailOutboxEntity entity, CancellationToken cancellationToken);

    /// <param name="lockUntilUtc">The time until the processing lock expires.</param>
    Task<List<EmailOutboxEntity>> ClaimPendingAsync(
        int batchSize,
        DateTime lockUntilUtc,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> MarkPublishedAsync(
        Guid outboxId,
        Guid lockToken,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> IncrementRetryAsync(
        Guid outboxId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> MarkFailedAsync(
        Guid outboxId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> ReleaseProcessingLockAsync(
        Guid outboxId,
        Guid lockToken,
        CancellationToken cancellationToken);
}
