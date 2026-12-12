namespace Portfolio.Application.Common.Interfaces.Messaging;

/// <summary>
/// Generates correlation identifiers for messaging operations.
/// </summary>
public interface ICorrelationIdGenerator
{
    Guid CreateCorrelationId();
}
