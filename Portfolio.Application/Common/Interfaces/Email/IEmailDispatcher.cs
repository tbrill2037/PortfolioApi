using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Queues email requests for asynchronous processing.
/// </summary>
public interface IEmailDispatcher
{
    Task QueueContactEmailAsync(ContactEmailRequest request, CancellationToken cancellationToken);

    Task QueueMarketingEmailAsync(
        EmailCampaignEntity campaign,
        EmailCampaignRecipientEntity recipient,
        IEmailTemplateModel templateModel,
        EmailCampaignTemplateDefinition template,
        CancellationToken cancellationToken
    );
}
