using MediatR;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiRouteMetrics;

/// <summary>
/// Handles requests to retrieve aggregated API metrics grouped by route.
/// </summary>
public sealed class GetApiRouteMetricsQueryHandler(IMonitoringMetricsService monitoringMetricsService)
    : IRequestHandler<GetApiRouteMetricsQuery, IReadOnlyList<ApiRouteMetricDto>>
{
    public async Task<IReadOnlyList<ApiRouteMetricDto>> Handle(
        GetApiRouteMetricsQuery request,
        CancellationToken cancellationToken
    )
    {
        return await monitoringMetricsService.GetRouteMetricsAsync(request.StartUtc, request.EndUtc, cancellationToken);
    }
}
