using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Processes pending email outbox messages.
/// </summary>
public interface IEmailOutboxProcessor
{
    Task<EmailOutboxProcessResultModel> ProcessAsync(CancellationToken cancellationToken);
}
