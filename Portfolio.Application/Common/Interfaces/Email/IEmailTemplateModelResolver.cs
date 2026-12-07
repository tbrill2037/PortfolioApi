
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Resolves the CLR model type associated with an email template.
/// </summary>
public interface IEmailTemplateModelResolver
{
    /// <summary>
    /// Resolves the model type for the specified email type and template path.
    /// </summary>
    Type Resolve(EmailType emailType, string templatePath);
}
