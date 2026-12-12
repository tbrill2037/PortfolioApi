namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents the template data used when rendering a newsletter email.
/// </summary>
public sealed record NewsletterEmailModel : IEmailTemplateModel
{
    public required string Title { get; init; }

    public required string Introduction { get; init; }

    public required IReadOnlyCollection<NewsletterSection> Sections { get; init; }

    public string? CallToActionText { get; init; }

    public string? CallToActionUrl { get; init; }
}

/// <summary>
/// Represents a section of newsletter content.
/// </summary>
public sealed record NewsletterSection
{
    public required string Heading { get; init; }

    public required string Content { get; init; }
}
