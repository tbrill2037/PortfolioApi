using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Defines persistence operations for managing email suppressions.
/// </summary>
public interface IEmailSuppressionRepository
{
    Task<bool> ExistsAsync(
        string normalizedEmailAddress,
        EmailSuppressionReason reason,
        CancellationToken cancellationToken
    );

    Task AddAsync(EmailSuppressionEntity suppression, CancellationToken cancellationToken);
}
