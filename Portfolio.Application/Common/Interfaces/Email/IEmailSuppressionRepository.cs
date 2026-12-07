using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailSuppressionRepository
{
    Task<bool> ExistsAsync(
        string normalizedEmailAddress,
        EmailSuppressionReason reason,
        CancellationToken cancellationToken);

    Task AddAsync(
        EmailSuppressionEntity suppression,
        CancellationToken cancellationToken);
}