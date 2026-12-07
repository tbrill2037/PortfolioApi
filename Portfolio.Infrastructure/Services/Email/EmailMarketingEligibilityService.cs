using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Determines whether a user can receive marketing emails.
/// </summary>
public sealed class EmailMarketingEligibilityService : IEmailMarketingEligibilityService
{
    private readonly IEmailConsentRepository _consentRepository;
    private readonly IEmailSuppressionRepository _suppressionRepository;
    private readonly IEmailMarketingEligibilityRepository _eligibilityRepository;

    public EmailMarketingEligibilityService(
        IEmailConsentRepository consentRepository,
        IEmailSuppressionRepository suppressionRepository,
        IEmailMarketingEligibilityRepository eligibilityRepository)
    {
        _consentRepository = consentRepository;
        _suppressionRepository = suppressionRepository;
        _eligibilityRepository = eligibilityRepository;
    }

    public async Task<bool> IsEligibleAsync(
        string userId,
        string emailAddress,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        var preference = await _consentRepository.GetPreferenceAsync(userId, cancellationToken);

        if (preference is null || !preference.MarketingOptIn)
            return false;

        var categoryPreference =
            await _consentRepository.GetCategoryPreferenceAsync(
                userId,
                category,
                cancellationToken);

        if (categoryPreference is null || !categoryPreference.IsOptedIn)
            return false;

        var normalizedEmailAddress = emailAddress.Trim().ToUpperInvariant();

        var isHardBounceSuppressed = await _suppressionRepository.ExistsAsync(
            normalizedEmailAddress,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        if (isHardBounceSuppressed)
            return false;

        var isComplaintSuppressed = await _suppressionRepository.ExistsAsync(
            normalizedEmailAddress,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        return !isComplaintSuppressed;
    }

    public Task<HashSet<string>> GetEligibleUserIdsAsync(EmailMarketingCategory category, CancellationToken cancellationToken)
    {
        return _eligibilityRepository.GetEligibleUserIdsAsync(category, cancellationToken);
    }

    public Task<HashSet<Guid>> GetEligibleRecipientIdsAsync(
        Guid campaignId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        return _eligibilityRepository.GetEligibleRecipientIdsAsync(
            campaignId,
            category,
            cancellationToken);
    }
}
