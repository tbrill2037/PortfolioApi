using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Composes rendered email content from an email message and its associated template.
/// </summary>
public interface IEmailComposer
{
    Task<EmailContent> ComposeAsync(EmailMessage message, CancellationToken cancellationToken);
}
