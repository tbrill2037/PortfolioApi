using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Email.Models;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Resolves campaign template keys to their corresponding email template definitions.
/// </summary>
public sealed class EmailCampaignTemplateResolver : IEmailCampaignTemplateResolver
{
    public EmailCampaignTemplateDefinition Resolve(string templateKey)
    {
        return templateKey switch
        {
            "Newsletter" => new EmailCampaignTemplateDefinition(EmailType.Marketing, EmailTemplatePaths.Newsletter),

            _ => throw new InvalidTemplateModelException($"Unknown campaign template key: {templateKey}"),
        };
    }
}
