using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Represents an email campaign and its lifecycle.
/// </summary>
public sealed class EmailCampaignEntity
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public EmailCampaignStatus Status { get; set; }

    public EmailMarketingCategory Category { get; set; }

    public string? TemplateData { get; set; }

    public required string TemplateKey { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime? ScheduledUtc { get; set; }

    public DateTime? CompletedUtc { get; set; }

    public Guid? ProcessingLockToken { get; set; }

    public DateTime? ProcessingLockUntilUtc { get; set; }

    public ICollection<EmailMessageEntity> EmailMessages { get; set; }
        = new List<EmailMessageEntity>();

    public ICollection<EmailCampaignRecipientEntity> Recipients { get; set; }
        = new List<EmailCampaignRecipientEntity>();
}