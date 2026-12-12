namespace Portfolio.Application.Common.Exceptions.Email;

/// <summary>
/// Represents an exception thrown when an email template is invalid.
/// </summary>
public sealed class InvalidEmailTemplateException(string templateName, Exception innerException)
    : EmailException($"The email template '{templateName}' is invalid.", innerException);
