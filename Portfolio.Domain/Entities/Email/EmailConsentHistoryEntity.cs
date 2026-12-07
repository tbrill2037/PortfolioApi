using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Records an auditable marketing consent action.
/// </summary>
public sealed class EmailConsentHistoryEntity
{
    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public UserEmailPreferenceEntity? Preference { get; set; }

    public EmailMarketingCategory? Category { get; set; }

    public EmailConsentAction Action { get; set; }

    public DateTime CreatedUtc { get; set; }

    public required string Source { get; set; }

    public required string ConsentVersion { get; set; }

    public string? IpAddress { get; set; }
}