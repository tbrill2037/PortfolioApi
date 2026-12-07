
using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;
using System.Diagnostics;

namespace Portfolio.Infra.Services.Email;

public sealed class EmailCampaignProcessor : IEmailCampaignProcessor
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailDispatcher _emailDispatcher;
    private readonly IEmailMarketingEligibilityService _eligibilityService;
    private readonly IEmailCampaignTemplateResolver _templateResolver;
    private readonly IEmailCampaignContentResolver _contentResolver;

    private const int RecipientBatchSize = 100;

    public EmailCampaignProcessor(
        ApplicationDbContext dbContext,
        IEmailDispatcher emailDispatcher,
        IEmailMarketingEligibilityService eligibilityService,
        IEmailCampaignTemplateResolver templateResolver,
        IEmailCampaignContentResolver contentResolver)
    {
        _dbContext = dbContext;
        _emailDispatcher = emailDispatcher;
        _eligibilityService = eligibilityService;
        _templateResolver = templateResolver;
        _contentResolver = contentResolver;
    }

    public async Task ProcessAsync(Guid campaignId, CancellationToken cancellationToken)
    {
        var lockToken = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var lockUntil = now.AddMinutes(5);

        var claimed = await _dbContext.EmailCampaigns
            .Where(x =>
                x.Id == campaignId &&
                (x.Status == EmailCampaignStatus.Draft ||
                 x.Status == EmailCampaignStatus.Scheduled ||
                 x.Status == EmailCampaignStatus.Processing) &&
                (x.ProcessingLockUntilUtc == null ||
                 x.ProcessingLockUntilUtc <= now))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.Status,
                    EmailCampaignStatus.Processing)
                .SetProperty(
                    x => x.ProcessingLockToken,
                    lockToken)
                .SetProperty(
                    x => x.ProcessingLockUntilUtc,
                    lockUntil),
                cancellationToken);

        if (claimed == 0)
        {
            var exists = await _dbContext.EmailCampaigns.AnyAsync(x => x.Id == campaignId, cancellationToken);

            if (!exists)
                throw new InvalidOperationException($"Email campaign {campaignId} was not found.");

            throw new InvalidOperationException($"Email campaign {campaignId} is unavailable for processing.");
        }

        try
        {
            var campaign = await _dbContext.EmailCampaigns
                .AsNoTracking()
                .SingleAsync(x => x.Id == campaignId, cancellationToken);

            if (string.IsNullOrWhiteSpace(campaign.TemplateData))
                throw new InvalidOperationException($"Email campaign {campaignId} has no template data.");

            var template = _templateResolver.Resolve(campaign.TemplateKey);

            var templateModel = _contentResolver.Resolve(campaign.TemplateKey, campaign.TemplateData);

            // Retrieve eligible recipients for the campaign based on the marketing category and other criteria.
            var eligibleRecipientIds = await _eligibilityService
                .GetEligibleRecipientIdsAsync(
                    campaignId,
                    campaign.Category,
                    cancellationToken);

            var lockRenewalTimer = Stopwatch.StartNew();

            while (true)
            {
                await RenewProcessingLockAsync(
                    campaignId,
                    lockToken,
                    cancellationToken);

                var recipients = await _dbContext.EmailCampaignRecipients
                    .Where(x =>
                        x.CampaignId == campaignId &&
                        x.Status == EmailCampaignRecipientStatus.Pending)
                    .OrderBy(x => x.CreatedUtc)
                    .ThenBy(x => x.Id)
                    .Take(RecipientBatchSize)
                    .ToListAsync(cancellationToken);

                if (recipients.Count == 0)
                    break;

                foreach (var recipient in recipients)
                {
                    if (lockRenewalTimer.Elapsed >= TimeSpan.FromSeconds(30))
                    {
                        await RenewProcessingLockAsync(
                            campaignId,
                            lockToken,
                            cancellationToken);

                        lockRenewalTimer.Restart();
                    }

                    if (eligibleRecipientIds.Contains(recipient.Id))
                        continue;

                    recipient.Status = EmailCampaignRecipientStatus.Skipped;
                    recipient.CompletedUtc = DateTime.UtcNow;
                    recipient.ErrorMessage = "Recipient is no longer eligible for marketing email.";
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                foreach (var recipient in recipients)
                {
                    if (lockRenewalTimer.Elapsed >= TimeSpan.FromSeconds(30))
                    {
                        await RenewProcessingLockAsync(
                            campaignId,
                            lockToken,
                            cancellationToken);

                        lockRenewalTimer.Restart();
                    }

                    if (!eligibleRecipientIds.Contains(recipient.Id))
                        continue;

                    cancellationToken.ThrowIfCancellationRequested();

                    await _emailDispatcher.QueueMarketingEmailAsync(
                        campaign,
                        recipient,
                        templateModel,
                        template,
                        cancellationToken);
                }
            }

            var completedUtc = DateTime.UtcNow;

            var completed = await _dbContext.EmailCampaigns
                .Where(x =>
                    x.Id == campaignId &&
                    x.Status == EmailCampaignStatus.Processing &&
                    x.ProcessingLockToken == lockToken)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, EmailCampaignStatus.Completed)
                    .SetProperty(x => x.CompletedUtc, completedUtc)
                    .SetProperty(x => x.ProcessingLockToken, (Guid?)null)
                    .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null),
                    cancellationToken);

            if (completed == 0)
            {
                throw new InvalidOperationException($"Campaign {campaignId} could not be marked as completed because its processing lock was lost.");
            }
        }
        finally
        {
            await _dbContext.EmailCampaigns
                .Where(x =>
                    x.Id == campaignId &&
                    x.Status == EmailCampaignStatus.Processing &&
                    x.ProcessingLockToken == lockToken)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.ProcessingLockToken, (Guid?)null)
                    .SetProperty(x => x.ProcessingLockUntilUtc, (DateTime?)null),
                    CancellationToken.None);
        }
    }

    private async Task RenewProcessingLockAsync(
        Guid campaignId,
        Guid lockToken,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var renewed = await _dbContext.EmailCampaigns
            .Where(x =>
                x.Id == campaignId &&
                x.Status == EmailCampaignStatus.Processing &&
                x.ProcessingLockToken == lockToken &&
                x.ProcessingLockUntilUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.ProcessingLockUntilUtc,
                    now.AddMinutes(5)),
                cancellationToken);

        if (renewed == 0)
        {
            throw new InvalidOperationException($"Campaign {campaignId} processing lock was lost or expired.");
        }
    }
}
