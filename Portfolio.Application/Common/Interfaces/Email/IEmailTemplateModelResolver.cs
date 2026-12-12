using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Resolves the CLR model type associated with an email template.
/// </summary>
public interface IEmailTemplateModelResolver
{
    Type Resolve(EmailType emailType, string templatePath);
}
