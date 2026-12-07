namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents a user eligible to receive a marketing email.
/// </summary>
public sealed record EmailMarketingEligibleUser(
    string UserId,
    string EmailAddress,
    string RecipientName);