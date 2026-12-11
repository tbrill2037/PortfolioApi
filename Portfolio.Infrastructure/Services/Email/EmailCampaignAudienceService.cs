
using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Builds and persists campaign recipient snapshots.
/// </summary>
public sealed class EmailCampaignAudienceService(
    ApplicationDbContext dbContext,
    IEmailMarketingEligibilityService eligibilityService)
    : IEmailCampaignAudienceService
{
    public async Task<int> BuildAudienceAsync(
        Guid campaignId,
        CancellationToken cancellationToken)
    {
        var campaign = await dbContext.EmailCampaigns
            .FirstOrDefaultAsync(
                x => x.Id == campaignId,
                cancellationToken);

        if (campaign is null)
            throw new KeyNotFoundException(
                $"Email campaign '{campaignId}' was not found.");

        if (campaign.Status is not EmailCampaignStatus.Draft
            and not EmailCampaignStatus.Scheduled)
        {
            throw new InvalidOperationException(
                $"Cannot build an audience for a campaign with status '{campaign.Status}'.");
        }

        if (!Enum.IsDefined(campaign.Category))
            throw new InvalidOperationException(
                $"Campaign '{campaignId}' has an invalid marketing category.");

        var existingUserIds = await dbContext.EmailCampaignRecipients
            .Where(x => x.CampaignId == campaignId)
            .Select(x => x.UserId)
            .ToHashSetAsync(cancellationToken);

        var eligibleUserIds = await eligibilityService
            .GetEligibleUserIdsAsync(
            campaign.Category,
            cancellationToken);

        eligibleUserIds.ExceptWith(existingUserIds);

        if (eligibleUserIds.Count == 0)
            return 0;

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(x => eligibleUserIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        var recipients = users.Select(user =>
            new EmailCampaignRecipientEntity
            {
                CampaignId = campaignId,
                UserId = user.Id,
                EmailAddress = user.Email!,
                RecipientName = user.FullName,
                Status = EmailCampaignRecipientStatus.Pending,
                CreatedUtc = now
            }).ToList();

        await dbContext.EmailCampaignRecipients.AddRangeAsync(
            recipients,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return recipients.Count;
    }
}
