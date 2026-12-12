namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Enforces the configured email provider sending rate.
/// </summary>
public interface IEmailProviderRateLimiter
{
    Task WaitAsync(CancellationToken cancellationToken);
}
