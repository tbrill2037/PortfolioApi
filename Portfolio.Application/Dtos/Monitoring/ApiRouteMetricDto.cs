namespace Portfolio.Application.Dtos.Monitoring;

/// <summary>
/// Represents aggregated API request metrics for a specific route.
/// </summary>
public sealed record ApiRouteMetricDto(string Route, long RequestCount, double AverageDurationMs);
