namespace Portfolio.Application.Dtos.Monitoring;

/// <summary>
/// Represents the distribution of API requests grouped by HTTP status code.
/// </summary>
public sealed record ApiStatusCodeDistributionDto(int StatusCode, long RequestCount);
