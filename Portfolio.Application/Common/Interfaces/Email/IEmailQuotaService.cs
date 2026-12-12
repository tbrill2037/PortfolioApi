namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Verifies that email sending is within the configured quota limits.
/// </summary>
public interface IEmailQuotaService
{
    Task CheckAsync(CancellationToken cancellationToken);
}
