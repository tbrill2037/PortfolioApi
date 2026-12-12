using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Processes email events received from the email provider.
/// </summary>
public interface IEmailEventProcessor
{
    Task ProcessAsync(EmailEvent emailEvent, CancellationToken cancellationToken);
}
