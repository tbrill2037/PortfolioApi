namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents the template data used when rendering a Contact Me email.
/// </summary>
public sealed record ContactEmailModel(
    string Name,
    string Email,
    string Message) : IEmailTemplateModel;