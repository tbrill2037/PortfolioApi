namespace Portfolio.Application.Dtos.Monitoring;

/// <summary>
/// Represents API request metrics aggregated into a time bucket.
/// </summary>
public sealed record ApiRequestMetricDataPointDto(
    DateTime TimeBucketUtc,
    long RequestCount,
    double AverageDurationMs,
    double MinDurationMs,
    double MaxDurationMs
);
