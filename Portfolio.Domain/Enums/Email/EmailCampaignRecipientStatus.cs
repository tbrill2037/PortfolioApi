namespace Portfolio.Domain.Enums.Email;

/// <summary>
/// Defines the processing states of an email campaign recipient.
/// </summary>
public enum EmailCampaignRecipientStatus
{
    Pending = 1,
    Queued = 2,
    Skipped = 3,
    Completed = 4,
    Failed = 5,
}
