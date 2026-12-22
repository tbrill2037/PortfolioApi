using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Common.Interfaces.Monitoring;

/// <summary>
/// Defines operations for retrieving aggregated API monitoring metrics.
/// </summary>
public interface IMonitoringMetricsService
{
    Task<ApiMonitoringOverviewDto> GetMonitoringOverviewAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<ApiRequestMetricDataPointDto>> GetRequestTimeSeriesAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<ApiStatusCodeDistributionDto>> GetStatusCodeDistributionAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<ApiRouteMetricDto>> GetRouteMetricsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken
    );
}
