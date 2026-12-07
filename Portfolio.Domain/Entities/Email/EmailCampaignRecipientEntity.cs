using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Represents a recipient and delivery state for an email campaign.
/// </summary>
public sealed class EmailCampaignRecipientEntity
{
    public Guid Id { get; set; }

    public Guid CampaignId { get; set; }

    public EmailCampaignEntity? Campaign { get; set; }

    public required string UserId { get; set; }

    public required string EmailAddress { get; set; }

    public required string RecipientName { get; set; }

    public Guid? EmailMessageId { get; set; }

    public EmailMessageEntity? EmailMessage { get; set; }

    public EmailCampaignRecipientStatus Status { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime? QueuedUtc { get; set; }

    public DateTime? CompletedUtc { get; set; }

    public string? ErrorMessage { get; set; }
}