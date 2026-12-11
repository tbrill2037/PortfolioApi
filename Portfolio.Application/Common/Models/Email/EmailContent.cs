namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents generated email content in HTML and plain text formats.
/// </summary>
public sealed record EmailContent(
    string HtmlBody,
    string TextBody);