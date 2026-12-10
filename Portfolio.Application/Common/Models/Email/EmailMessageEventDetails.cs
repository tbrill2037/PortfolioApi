using Portfolio.Domain.Entities.Email;

namespace Portfolio.Application.Common.Models.Email;

public sealed record EmailMessageEventDetails(EmailMessageEntity Email, Guid? CampaignRecipientId);