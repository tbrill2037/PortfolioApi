using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Interfaces.Messaging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Email.Configuration;
using Portfolio.Infra.Email.Models;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Creates and queues outbound email messages.
/// </summary>
public sealed class EmailDispatcher(
    IEmailQueue emailQueue,
    IOptions<EmailOptions> options,
    ICorrelationIdGenerator idGenerator,
    IEmailCooldownService cooldownService,
    IClientIpService clientIpService)
    : IEmailDispatcher
{
    /// <summary>
    /// Creates and queues a contact request email.
    /// </summary>
    public async Task QueueContactEmailAsync(ContactEmailRequest request, CancellationToken cancellationToken)
    {
        var clientIp = clientIpService.GetClientIp();

        await cooldownService.CheckAsync(
            new EmailCooldownContext
            {
                EmailAddress = request.Email,
                IpAddress = clientIp,
                EmailType = EmailType.Contact
            },
            cancellationToken);

        var email = new EmailMessage
        {
            CorrelationId = idGenerator.CreateCorrelationId(),

            RecipientEmail = new EmailAddress(
                Address: options.Value.FromEmail,
                DisplayName: options.Value.FromName),

            SenderEmail = new EmailAddress(
                Address: request.Email,
                DisplayName: request.Name),

            Subject = EmailTemplateSubjects.Contact,
            TemplateType = EmailType.Contact,
            TemplatePath = EmailTemplatePaths.Contact,

            TemplateModel = new ContactEmailModel(
                Name: request.Name,
                Email: request.Email,
                Message: request.Message),

            Resources =
            [
                EmailResourceFactory.CreateEmbedded("logo.png", "logo"),
                EmailResourceFactory.CreateEmbedded("logo.png", "portfolio-icon"),
                EmailResourceFactory.CreateEmbedded("github.png", "github-icon"),
                EmailResourceFactory.CreateEmbedded("linkedin.png", "linkedin-icon"),
                EmailResourceFactory.CreateEmbedded("stackoverflow.png", "stackoverflow-icon")
            ]
        };

        await emailQueue.EnqueueAsync(
            email,
            cancellationToken);
    }

    public async Task QueueMarketingEmailAsync(
        EmailCampaignEntity campaign,
        EmailCampaignRecipientEntity recipient,
        IEmailTemplateModel templateModel,
        EmailCampaignTemplateDefinition template,
        CancellationToken cancellationToken)
    {
        if (templateModel is not NewsletterEmailModel newsletterModel)
            throw new InvalidOperationException($"Unexpected template model for campaign {campaign.Id}.");

        var email = new EmailMessage
        {
            CampaignId = campaign.Id,
            CampaignRecipientId = recipient.Id,

            CorrelationId = idGenerator.CreateCorrelationId(),

            RecipientEmail = new EmailAddress(
                Address: recipient.EmailAddress,
                DisplayName: recipient.RecipientName),

            SenderEmail = new EmailAddress(
                Address: options.Value.FromEmail,
                DisplayName: options.Value.FromName),

            Subject = newsletterModel.Title,
            TemplateType = template.EmailType,
            TemplatePath = template.TemplatePath,
            TemplateModel = newsletterModel,

            Resources =
            [
                EmailResourceFactory.CreateEmbedded("logo.png", "logo"),
                EmailResourceFactory.CreateEmbedded("logo.png", "portfolio-icon"),
                EmailResourceFactory.CreateEmbedded("github.png", "github-icon"),
                EmailResourceFactory.CreateEmbedded("linkedin.png", "linkedin-icon"),
                EmailResourceFactory.CreateEmbedded("stackoverflow.png", "stackoverflow-icon")
            ]
        };

        await emailQueue.EnqueueAsync(email, cancellationToken);
    }
}