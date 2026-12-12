namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Loads the content of an email template.
/// </summary>
public interface IEmailTemplateLoader
{
    Task<string> LoadAsync(string templatePath, CancellationToken cancellationToken);
}
