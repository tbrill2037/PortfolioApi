using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for email message lifecycle management.
/// </summary>
public interface IEmailRepository
{
    Task AddAsync(EmailMessageEntity email, CancellationToken cancellationToken);

    Task<EmailMessageEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<EmailMessageEventDetails?> GetEventDetailsByProviderMessageIdAsync(
        string providerMessageId,
        CancellationToken cancellationToken);

    Task<ProcessingLockResult> TryAcquireProcessingLockAsync(
        Guid emailId,
        DateTime lockUntilUtc,
        CancellationToken cancellationToken);

    Task ReleaseProcessingLockAsync(
        Guid emailId,
        Guid lockToken,
        CancellationToken cancellationToken);

    Task<bool> MarkSentAsync(
        Guid emailId,
        Guid lockToken,
        string providerMessageId,
        CancellationToken cancellationToken);

    Task<bool> MarkFailedAsync(
        Guid emailId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);

    Task<bool> MarkDeadLetteredAsync(
        Guid emailId,
        string errorMessage,
        CancellationToken cancellationToken);

    Task<bool> RecordFailedAttemptAsync(
        Guid emailId,
        Guid lockToken,
        string errorMessage,
        CancellationToken cancellationToken);
}
