namespace Portfolio.Application.Common.Exceptions;

/// <summary>
/// Represents an exception thrown when authentication fails or access is denied.
/// </summary>
public sealed class UnauthorizedException(string message) : Exception(message);
