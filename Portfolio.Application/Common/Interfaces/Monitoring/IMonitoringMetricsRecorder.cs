namespace Portfolio.Application.Common.Interfaces.Monitoring;

/// <summary>
/// Defines operations for recording API request metrics.
/// </summary>
public interface IMonitoringMetricsRecorder
{
    Task RecordApiRequestAsync(
        string route,
        string method,
        int statusCode,
        double durationMs,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default
    );
}
