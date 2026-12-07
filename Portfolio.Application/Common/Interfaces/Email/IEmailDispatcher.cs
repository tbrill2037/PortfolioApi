using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Queues email requests for asynchronous processing.
/// </summary>
public interface IEmailDispatcher
{
    /// <summary>
    /// Queues a Contact Me email for asynchronous processing.
    /// </summary>
    /// <param name="request">The Contact Me email request.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    Task QueueContactEmailAsync(ContactEmailRequestDTO request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues a marketing campaign email for asynchronous processing.
    /// </summary>
    /// <param name="campaign">The email campaign.</param>
    /// <param name="recipient">The campaign recipient.</param>
    /// <param name="templateModel">The resolved email template model.</param>
    /// <param name="template">The campaign email template definition.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    Task QueueMarketingEmailAsync(
        EmailCampaignEntity campaign,
        EmailCampaignRecipientEntity recipient,
        IEmailTemplateModel templateModel,
        EmailCampaignTemplateDefinition template,
        CancellationToken cancellationToken = default);
}