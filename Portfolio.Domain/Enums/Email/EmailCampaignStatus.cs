namespace Portfolio.Domain.Enums.Email;

/// <summary>
/// Represents the processing status of an email campaign.
/// </summary>
public enum EmailCampaignStatus
{
    Draft = 1,
    Scheduled = 2,
    Processing = 3,
    Completed = 4,
    Cancelled = 5,
    Failed = 6,
}
