using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailCampaignContentResolver
{
    IEmailTemplateModel Resolve(string templateKey, string templateData);
}
