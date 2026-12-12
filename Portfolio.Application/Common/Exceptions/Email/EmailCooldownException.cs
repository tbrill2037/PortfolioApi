using Portfolio.Application.Common.Exceptions.Email;

namespace Portfolio.Application.Common.Exceptions;

/// <summary>
/// Represents an exception thrown when an email request is blocked due to a cooldown period.
/// </summary>
public sealed class EmailCooldownException(TimeSpan remaining)
    : EmailException("Email request is temporarily blocked. Please try again later.")
{
    public TimeSpan Remaining { get; } = remaining;
}
