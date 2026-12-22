using Portfolio.Domain.Entities.Monitoring;

namespace Portfolio.Application.Common.Interfaces.Monitoring;

/// <summary>
/// Defines data access operations for storing and retrieving aggregated API request metrics.
/// </summary>
public interface IMonitoringMetricsRepository
{
    Task UpsertApiRequestMetricAsync(ApiRequestMetricEntity metric, CancellationToken cancellationToken);

    Task<IReadOnlyList<ApiRequestMetricEntity>> GetApiRequestMetricsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken
    );
}
