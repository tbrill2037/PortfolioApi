namespace Portfolio.Application.Common.Exceptions;

/// <summary>
/// Represents an exception thrown when a request conflicts with the current application state.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
