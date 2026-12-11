using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents email message details associated with a provider event.
/// </summary>
public sealed record EmailMessageEventDetails(
    EmailMessageEntity Email,
    Guid? CampaignRecipientId);