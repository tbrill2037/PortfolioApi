using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Email.Models;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Resolves the CLR model type associated with an email template.
/// </summary>
public sealed class EmailTemplateModelResolver : IEmailTemplateModelResolver
{
    /// <summary>
    /// Resolves the model type for the specified email template name.
    /// </summary>
    public Type Resolve(EmailType emailType, string templatePath)
    {
        return emailType switch
        {
            EmailType.Contact => typeof(ContactEmailModel),

            EmailType.Marketing when templatePath == EmailTemplatePaths.Newsletter => typeof(NewsletterEmailModel),

            _ => throw new InvalidTemplateModelException($"{emailType}: {templatePath}"),
        };
    }
}
