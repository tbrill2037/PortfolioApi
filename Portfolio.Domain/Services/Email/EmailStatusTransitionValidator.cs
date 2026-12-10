using Portfolio.Domain.Enums.Email;

namespace Portfolio.Domain.Services.Email;

/// <summary>
/// Provides validation rules for email lifecycle state transitions.
/// </summary>
public static class EmailStatusTransitionValidator
{
    /// <summary>
    /// Determines whether an email event is valid for the current email status.
    /// </summary>
    public static bool CanTransition(
        EmailStatus currentStatus,
        EmailEventType eventType)
    {
        return eventType switch
        {
            EmailEventType.Unknown =>
                false,

            EmailEventType.Send =>
                currentStatus is EmailStatus.Pending
                    or EmailStatus.Processing
                    or EmailStatus.Retrying,

            EmailEventType.Delivery =>
                currentStatus is EmailStatus.Sent
                    or EmailStatus.Delivered,

            EmailEventType.Bounce =>
                currentStatus is EmailStatus.Sent
                    or EmailStatus.Delivered
                    or EmailStatus.Bounced,

            EmailEventType.Complaint =>
                currentStatus is EmailStatus.Sent
                    or EmailStatus.Complained,

            EmailEventType.Reject =>
                currentStatus is EmailStatus.Pending
                    or EmailStatus.Processing,

            EmailEventType.RenderingFailure =>
                currentStatus is EmailStatus.Sent,

            EmailEventType.Open =>
                currentStatus is EmailStatus.Delivered,

            EmailEventType.Click =>
                currentStatus is EmailStatus.Delivered,

            EmailEventType.DeliveryDelay =>
                currentStatus is EmailStatus.DeliveryDelay,

            EmailEventType.Subscription =>
                currentStatus is EmailStatus.Subscription,

            _ =>
                false
        };
    }
}