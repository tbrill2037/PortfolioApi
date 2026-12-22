using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailConsentService
{
    Task SetMasterConsentAsync(
        string userId,
        bool isOptedIn,
        string source,
        string consentVersion,
        string? ipAddress,
        CancellationToken cancellationToken
    );

    Task SetCategoryConsentAsync(
        string userId,
        EmailMarketingCategory category,
        bool isOptedIn,
        string source,
        string consentVersion,
        string? ipAddress,
        CancellationToken cancellationToken
    );
}
