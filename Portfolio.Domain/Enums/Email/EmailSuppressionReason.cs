namespace Portfolio.Domain.Enums.Email;

/// <summary>
/// Represents the reason an email address is suppressed from receiving emails.
/// </summary>
public enum EmailSuppressionReason
{
    HardBounce = 1,
    Complaint = 2,
}
