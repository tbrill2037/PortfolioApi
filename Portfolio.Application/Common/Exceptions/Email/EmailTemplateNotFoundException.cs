namespace Portfolio.Application.Common.Exceptions.Email;

/// <summary>
/// Represents an exception thrown when an email template cannot be found.
/// </summary>
public sealed class EmailTemplateNotFoundException(string templatePath, Exception innerException)
    : EmailException($"Email template '{templatePath}' was not found.", innerException)
{
        public string TemplatePath = templatePath;
}
