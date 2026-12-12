namespace Portfolio.Application.Common.Exceptions.Email;

/// <summary>
/// Represents an exception that occurs when an email fails during the composition process.
/// </summary>
public sealed class EmailCompositionException(string templateName, Exception innerException)
    : EmailException($"Failed to compose email '{templateName}'.", innerException);
