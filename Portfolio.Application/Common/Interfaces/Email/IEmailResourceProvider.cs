using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides access to email resources from a specific resource source.
/// </summary>
public interface IEmailResourceProvider
{
    EmailResourceType ResourceType { get; }

    Task<byte[]> GetAsync(EmailResource resource, CancellationToken cancellationToken);
}
