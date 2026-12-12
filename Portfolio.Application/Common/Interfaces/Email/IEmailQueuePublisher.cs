using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Publishes email messages to a provider-managed queue.
/// </summary>
public interface IEmailQueuePublisher
{
    Task<string> PublishAsync(EmailMessage message, CancellationToken cancellationToken);
}
