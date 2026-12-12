using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for archived dead-letter email messages.
/// </summary>
public interface IEmailDeadLetterRepository
{
    Task AddAsync(EmailDeadLetterEntity entity, CancellationToken cancellationToken);
}
