namespace Portfolio.Application.Common.Exceptions;

/// <summary>
/// Represents an exception thrown when a user does not have permission to perform an action.
/// </summary>
public sealed class ForbiddenException(string message) : Exception(message);
