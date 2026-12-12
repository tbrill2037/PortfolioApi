using Portfolio.Application.Common.Interfaces.Messaging;

namespace Portfolio.Infra.Services.Messaging;

/// <summary>
/// Generates unique identifiers used for request correlation.
/// </summary>
public sealed class CorrelationIdGenerator : ICorrelationIdGenerator
{
    public Guid CreateCorrelationId() => Guid.NewGuid();
}
