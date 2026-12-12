namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Notifies the email outbox processor that new messages are available.
/// </summary>
public interface IEmailOutboxNotifier
{
    Task NotifyAsync(Guid emailId, CancellationToken cancellationToken);
}
