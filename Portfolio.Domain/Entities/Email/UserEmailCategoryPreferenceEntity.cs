using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

public sealed class UserEmailCategoryPreferenceEntity
{
    public required string UserId { get; set; }

    public UserEmailPreferenceEntity? Preference { get; set; }

    public EmailMarketingCategory Category { get; set; }

    public bool IsOptedIn { get; set; }

    public DateTime? OptedInUtc { get; set; }

    public DateTime? UnsubscribedUtc { get; set; }
}
