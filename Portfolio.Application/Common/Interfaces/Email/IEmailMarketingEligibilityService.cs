using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Defines operations for determining email marketing eligibility based on user preferences and consent.
/// </summary>
public interface IEmailMarketingEligibilityService
{
    Task<bool> IsEligibleAsync(
        string userId,
        string emailAddress,
        EmailMarketingCategory category,
        CancellationToken cancellationToken);

    Task<HashSet<string>> GetEligibleUserIdsAsync(
        EmailMarketingCategory category,
        CancellationToken cancellationToken);

    Task<HashSet<Guid>> GetEligibleRecipientIdsAsync(
        Guid campaignId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken);
}
