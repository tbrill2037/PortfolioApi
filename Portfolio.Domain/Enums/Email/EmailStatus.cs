namespace Portfolio.Domain.Enums.Email;

/// <summary>
/// Defines the lifecycle states of an email message during processing and delivery.
/// </summary>
public enum EmailStatus
{
    Pending = 1,
    Processing = 2,
    Retrying = 3,

    /// <summary>
    /// The email provider accepted the email request.
    /// </summary>
    Sent = 4,

    /// <summary>
    /// Permanent application failure; do not retry.
    /// </summary>
    Failed = 5,

    Rejected = 6,
    Delivered = 7,
    Bounced = 8,
    Complained = 9,
    Opened = 10,
    Clicked = 11,
    DeliveryDelay = 12,
    Subscription = 13,

    /// <summary>
    /// Queue retries exhausted.
    /// </summary>
    DeadLettered = 14,
}
