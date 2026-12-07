namespace Portfolio.Application.Common.Models.Email;

public sealed class NewsletterEmailModel : IEmailTemplateModel
{
    public required string Title { get; init; }

    public required string Introduction { get; init; }

    public required IReadOnlyCollection<NewsletterSection> Sections { get; init; }

    public string? CallToActionText { get; init; }

    public string? CallToActionUrl { get; init; }
}

public sealed class NewsletterSection
{
    public required string Heading { get; init; }

    public required string Content { get; init; }
}