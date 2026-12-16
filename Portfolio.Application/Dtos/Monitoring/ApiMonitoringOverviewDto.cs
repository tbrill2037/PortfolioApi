namespace Portfolio.Application.Dtos.Monitoring;

public sealed record ApiMonitoringOverviewDto(
    IReadOnlyList<ApiRequestMetricDataPointDto> Requests,
    IReadOnlyList<ApiStatusCodeDistributionDto> StatusCodes,
    IReadOnlyList<ApiRouteMetricDto> Routes,
    DateTime GeneratedAtUtc
);
