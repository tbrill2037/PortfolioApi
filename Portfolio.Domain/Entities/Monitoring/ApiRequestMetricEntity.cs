namespace Portfolio.Domain.Entities.Monitoring;

/// <summary>
/// Represents aggregated API request metrics for a specific time bucket, route, HTTP method, and status code.
/// </summary>
public sealed class ApiRequestMetricEntity
{
    public required DateTime TimeBucketUtc { get; set; }

    public required string Route { get; set; }

    public required string Method { get; set; }

    public required int StatusCode { get; set; }

    public required long RequestCount { get; set; }

    public required double TotalDurationMs { get; set; }

    public required double MinDurationMs { get; set; }

    public required double MaxDurationMs { get; set; }
}
