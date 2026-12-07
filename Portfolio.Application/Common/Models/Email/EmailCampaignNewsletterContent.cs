namespace Portfolio.Application.Common.Models.Email;

public sealed class EmailCampaignNewsletterContent
{
    public required string Title { get; init; }

    public required string Introduction { get; init; }

    public required IReadOnlyCollection<NewsletterSection> Sections { get; init; }

    public string? CallToActionText { get; init; }

    public string? CallToActionUrl { get; init; }
}