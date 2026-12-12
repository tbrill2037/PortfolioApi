namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Enforces the configured email sending rate.
/// </summary>
public interface IEmailRateLimiter
{
    Task WaitAsync(CancellationToken cancellationToken);
}
