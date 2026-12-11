using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Determines whether a user can receive marketing emails.
/// </summary>
public sealed class EmailMarketingEligibilityService(
    IEmailConsentRepository consentRepository,
    IEmailSuppressionRepository suppressionRepository,
    IEmailMarketingEligibilityRepository eligibilityRepository)
    : IEmailMarketingEligibilityService
{
    public async Task<bool> IsEligibleAsync(
        string userId,
        string emailAddress,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        var preference = await consentRepository.GetPreferenceAsync(userId, cancellationToken);

        if (preference is null || !preference.MarketingOptIn)
            return false;

        var categoryPreference =
            await consentRepository.GetCategoryPreferenceAsync(
                userId,
                category,
                cancellationToken);

        if (categoryPreference is null || !categoryPreference.IsOptedIn)
            return false;

        var normalizedEmailAddress = emailAddress.Trim().ToUpperInvariant();

        var isHardBounceSuppressed = await suppressionRepository.ExistsAsync(
            normalizedEmailAddress,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        if (isHardBounceSuppressed)
            return false;

        var isComplaintSuppressed = await suppressionRepository.ExistsAsync(
            normalizedEmailAddress,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        return !isComplaintSuppressed;
    }

    public Task<HashSet<string>> GetEligibleUserIdsAsync(EmailMarketingCategory category, CancellationToken cancellationToken)
    {
        return eligibilityRepository.GetEligibleUserIdsAsync(category, cancellationToken);
    }

    public Task<HashSet<Guid>> GetEligibleRecipientIdsAsync(
        Guid campaignId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        return eligibilityRepository.GetEligibleRecipientIdsAsync(
            campaignId,
            category,
            cancellationToken);
    }
}
