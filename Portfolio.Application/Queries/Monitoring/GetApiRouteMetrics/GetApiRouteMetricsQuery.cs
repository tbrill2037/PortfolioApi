using MediatR;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiRouteMetrics;

/// <summary>
/// Retrieves aggregated API request metrics by route within the specified UTC date range.
/// </summary>
public sealed record GetApiRouteMetricsQuery(DateTime StartUtc, DateTime EndUtc)
    : IRequest<IReadOnlyList<ApiRouteMetricDto>>;
