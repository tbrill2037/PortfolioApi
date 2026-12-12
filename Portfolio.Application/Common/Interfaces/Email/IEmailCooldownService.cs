using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Enforces cooldown rules for outgoing email requests.
/// </summary>
public interface IEmailCooldownService
{
    /// <param name="context">The context used to evaluate the cooldown.</param>
    Task CheckAsync(EmailCooldownContext context, CancellationToken cancellationToken);
}
