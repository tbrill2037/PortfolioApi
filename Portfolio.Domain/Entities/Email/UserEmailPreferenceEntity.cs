namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Represents a user's current email marketing preferences.
/// </summary>
public sealed class UserEmailPreferenceEntity
{
    public required string UserId { get; set; }

    public bool MarketingOptIn { get; set; }

    public DateTime? OptedInUtc { get; set; }

    public DateTime? UnsubscribedUtc { get; set; }

    public ICollection<UserEmailCategoryPreferenceEntity> CategoryPreferences { get; set; }
        = new List<UserEmailCategoryPreferenceEntity>();

    public ICollection<EmailConsentHistoryEntity> ConsentHistory { get; set; }
        = new List<EmailConsentHistoryEntity>();
}