using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides persistence operations for tracking email request cooldowns.
/// </summary>
public interface IEmailCooldownRepository
{
    Task<EmailRequestEntity?> GetLastRequestAsync(EmailCooldownContext context, CancellationToken cancellationToken);

    Task AddAsync(EmailRequestEntity request, CancellationToken cancellationToken);
}
