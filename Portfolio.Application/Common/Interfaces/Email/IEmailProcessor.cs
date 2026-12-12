using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Processes email messages for delivery.
/// </summary>
public interface IEmailProcessor
{
    Task<EmailProcessResultModel> ProcessAsync(EmailMessage email, CancellationToken cancellationToken);
}
