namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents an email address with display name.
/// </summary>
public sealed record EmailAddress(
    string Address,
    string DisplayName);