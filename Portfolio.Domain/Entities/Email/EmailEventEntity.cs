using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Entities.Email;

/// <summary>
/// Represents an event received from an email delivery provider.
/// </summary>
public sealed class EmailEventEntity : BaseEntity
{
    public Guid EmailMessageId { get; set; }

    public EmailMessageEntity? EmailMessage { get; set; }

    /// <summary>
    /// The email provider's message identifier associated with this event.
    /// </summary>
    public required string ProviderMessageId { get; set; }

    /// <summary>
    /// The identifier assigned to the event by the transport system.
    /// </summary>
    public string? TransportMessageId { get; set; }

    /// <summary>
    /// The messaging topic through which the provider event was received.
    /// </summary>
    public string? TransportTopic { get; set; }

    public EmailEventType EventType { get; set; }

    public required string PayloadJson { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime ReceivedUtc { get; set; }
}
