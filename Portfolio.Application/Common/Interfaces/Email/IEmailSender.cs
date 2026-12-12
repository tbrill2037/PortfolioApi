using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Sends composed email messages.
/// </summary>
public interface IEmailSender
{
    Task<string> SendAsync(EmailMessage message, string htmlBody, string textBody, CancellationToken cancellationToken);
}
