using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for email message lifecycle management.
/// </summary>
public interface IEmailRepository
{
    Task AddAsync(EmailMessageEntity email, CancellationToken cancellationToken);

    Task<EmailMessageEntity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <param name="providerMessageId">The email provider's message identifier.</param>
    Task<EmailMessageEventDetails?> GetEventDetailsByProviderMessageIdAsync(
        string providerMessageId,
        CancellationToken cancellationToken);

    /// <param name="lockUntilUtc">The time until the processing lock expires.</param>
    Task<ProcessingLockResult> TryAcquireProcessingLockAsync(
        Guid emailId,
        DateTime lockUntilUtc,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task ReleaseProcessingLockAsync(
        Guid emailId,
        Guid lockToken,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    /// <param name="providerMessageId">The email provider's message identifier.</param>
    Task<bool> MarkSentAsync(
        Guid emailId,
        Guid lockToken,
        string providerMessageId,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> MarkFailedAsync(
        Guid emailId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);

    Task<bool> MarkDeadLetteredAsync(
        Guid emailId,
        string errorMessage,
        CancellationToken cancellationToken);

    /// <param name="lockToken">The processing lock token.</param>
    Task<bool> RecordFailedAttemptAsync(
        Guid emailId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);
}