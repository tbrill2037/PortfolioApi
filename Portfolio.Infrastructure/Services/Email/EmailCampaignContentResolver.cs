using System.Text.Json;
using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Serialization;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Resolves serialized campaign template data into strongly typed email template models.
/// </summary>
public sealed class EmailCampaignContentResolver(IEmailCampaignTemplateResolver templateResolver)
    : IEmailCampaignContentResolver
{
    public IEmailTemplateModel Resolve(string templateKey, string templateData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templateData);

        templateResolver.Resolve(templateKey);

        return templateKey switch
        {
            "Newsletter" => ResolveNewsletter(templateData),

            _ => throw new InvalidTemplateModelException(templateKey),
        };
    }

    private static NewsletterEmailModel ResolveNewsletter(string templateData)
    {
        var content = JsonSerializer.Deserialize<EmailCampaignNewsletterContent>(
            templateData,
            JsonSerializerOptionsDefaults.Default
        ) ?? throw new InvalidTemplateModelException("Newsletter");

        return new NewsletterEmailModel
        {
            Title = content.Title,
            Introduction = content.Introduction,
            Sections = content.Sections,
            CallToActionText = content.CallToActionText,
            CallToActionUrl = content.CallToActionUrl,
        };
    }
}
