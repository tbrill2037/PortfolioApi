using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Represents an email address that is suppressed from marketing delivery.
/// </summary>
public sealed class EmailSuppressionEntity
{
    public Guid Id { get; set; }

    public required string NormalizedEmailAddress { get; set; }

    public EmailSuppressionReason Reason { get; set; }

    public DateTime CreatedUtc { get; set; }

    public string? ProviderMessageId { get; set; }

    public string? Details { get; set; }
}