using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Resolves email resources using the appropriate resource provider.
/// </summary>
public interface IEmailResourceResolver
{
    Task<byte[]> ResolveAsync(EmailResource resource, CancellationToken cancellationToken);
}
