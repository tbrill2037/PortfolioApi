using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Manages email address suppressions.
/// </summary>
public interface IEmailSuppressionService
{
    Task ProcessAsync(string recipientEmail, EmailEvent emailEvent, CancellationToken cancellationToken);
}
