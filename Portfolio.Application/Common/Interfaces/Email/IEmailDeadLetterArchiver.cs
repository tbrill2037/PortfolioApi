using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Archives email messages that have been moved to the dead-letter queue.
/// </summary>
public interface IEmailDeadLetterArchiver
{
    Task ArchiveAsync(
        EmailDeadLetterMessage message,
        EmailMessage? email,
        Exception? exception,
        CancellationToken cancellationToken
    );
}
