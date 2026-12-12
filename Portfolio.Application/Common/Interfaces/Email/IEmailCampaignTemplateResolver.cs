using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailCampaignTemplateResolver
{
    EmailCampaignTemplateDefinition Resolve(string templateKey);
}
