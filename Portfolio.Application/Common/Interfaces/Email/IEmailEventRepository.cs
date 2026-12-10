using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for email events.
/// </summary>
public interface IEmailEventRepository
{
    Task AddAsync(
        EmailMessageEntity email,
        EmailEvent emailEvent,
        EmailEventType eventType,
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(
        string transportMessageId,
        CancellationToken cancellationToken);
}