using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Retrieves users eligible for email marketing campaigns.
/// </summary>
public sealed class EmailMarketingEligibilityRepository
    : IEmailMarketingEligibilityRepository
{
    private readonly ApplicationDbContext _dbContext;

    public EmailMarketingEligibilityRepository(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HashSet<string>> GetEligibleUserIdsAsync(EmailMarketingCategory category, CancellationToken cancellationToken)
    {
        return await (
            from user in _dbContext.Users
            join preference in _dbContext.UserEmailPreferences
                on user.Id equals preference.UserId
            join categoryPreference in _dbContext.UserEmailCategoryPreferences
                on user.Id equals categoryPreference.UserId
            where user.EmailConfirmed
                && user.Email != null
                && preference.MarketingOptIn
                && categoryPreference.Category == category
                && categoryPreference.IsOptedIn
                && !_dbContext.EmailSuppressions.Any(suppression =>
                    suppression.NormalizedEmailAddress ==
                        user.Email!.Trim().ToUpper()
                    && (suppression.Reason == EmailSuppressionReason.HardBounce
                        || suppression.Reason == EmailSuppressionReason.Complaint))
            select user.Id
        ).ToHashSetAsync(cancellationToken);
    }

    public async Task<HashSet<Guid>> GetEligibleRecipientIdsAsync(
        Guid campaignId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        return await (
            from recipient in _dbContext.EmailCampaignRecipients
            join user in _dbContext.Users
                on recipient.UserId equals user.Id
            join preference in _dbContext.UserEmailPreferences
                on user.Id equals preference.UserId
            join categoryPreference in _dbContext.UserEmailCategoryPreferences
                on user.Id equals categoryPreference.UserId
            where recipient.CampaignId == campaignId
                && recipient.Status == EmailCampaignRecipientStatus.Pending
                && user.EmailConfirmed
                && user.Email != null
                && user.NormalizedEmail == recipient.EmailAddress.Trim().ToUpper()
                && preference.MarketingOptIn
                && categoryPreference.Category == category
                && categoryPreference.IsOptedIn
                && !_dbContext.EmailSuppressions.Any(suppression =>
                    suppression.NormalizedEmailAddress ==
                        recipient.EmailAddress.Trim().ToUpper()
                    && (suppression.Reason == EmailSuppressionReason.HardBounce
                        || suppression.Reason == EmailSuppressionReason.Complaint))
            select recipient.Id
        ).ToHashSetAsync(cancellationToken);
    }
}