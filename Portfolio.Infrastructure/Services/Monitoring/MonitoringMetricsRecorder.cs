using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Domain.Entities.Monitoring;

namespace Portfolio.Infra.Services.Monitoring;

/// <summary>
/// Records API request metrics by aggregating requests into UTC minute-based time buckets.
/// </summary>
public sealed class MonitoringMetricsRecorder(IMonitoringMetricsRepository metricsRepository)
    : IMonitoringMetricsRecorder
{
    public Task RecordApiRequestAsync(
        string route,
        string method,
        int statusCode,
        double durationMs,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default
    )
    {
        var timeBucketUtc = new DateTime(
            timestampUtc.Year,
            timestampUtc.Month,
            timestampUtc.Day,
            timestampUtc.Hour,
            timestampUtc.Minute,
            0,
            DateTimeKind.Utc
        );

        var metric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = timeBucketUtc,
            Route = route,
            Method = method,
            StatusCode = statusCode,
            RequestCount = 1,
            TotalDurationMs = durationMs,
            MinDurationMs = durationMs,
            MaxDurationMs = durationMs,
        };

        return metricsRepository.UpsertApiRequestMetricAsync(metric, cancellationToken);
    }
}
