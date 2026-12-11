namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents the data required to submit a contact email request.
/// </summary>
public sealed record ContactEmailRequest(
    string Email,
    string Name,
    string Message);