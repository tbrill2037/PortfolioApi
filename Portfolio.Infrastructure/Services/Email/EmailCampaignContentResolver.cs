using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Serialization;
using System.Text.Json;

namespace Portfolio.Infra.Services.Email;

public sealed class EmailCampaignContentResolver : IEmailCampaignContentResolver
{
    private readonly IEmailCampaignTemplateResolver _templateResolver;

    public EmailCampaignContentResolver(IEmailCampaignTemplateResolver templateResolver)
    {
        _templateResolver = templateResolver;
    }

    public IEmailTemplateModel Resolve(string templateKey, string templateData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templateData);

        _templateResolver.Resolve(templateKey);

        return templateKey switch
        {
            "Newsletter" => ResolveNewsletter(templateData),

            _ => throw new InvalidTemplateModelException(templateKey)
        };
    }

    private static NewsletterEmailModel ResolveNewsletter(string templateData)
    {
        var content = JsonSerializer.Deserialize<EmailCampaignNewsletterContent>(templateData, JsonSerializerOptionsDefaults.Default)
            ?? throw new InvalidTemplateModelException("Newsletter");

        return new NewsletterEmailModel
        {
            Title = content.Title,
            Introduction = content.Introduction,
            Sections = content.Sections,
            CallToActionText = content.CallToActionText,
            CallToActionUrl = content.CallToActionUrl
        };
    }
}