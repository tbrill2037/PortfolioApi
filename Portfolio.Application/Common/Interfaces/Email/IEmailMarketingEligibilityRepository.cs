using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Provides queries for determining email marketing recipient eligibility.
/// </summary>
public interface IEmailMarketingEligibilityRepository
{
    Task<HashSet<string>> GetEligibleUserIdsAsync(
        EmailMarketingCategory category,
        CancellationToken cancellationToken);

    Task<HashSet<Guid>> GetEligibleRecipientIdsAsync(
        Guid campaignId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken);
}
