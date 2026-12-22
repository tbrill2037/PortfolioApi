using MediatR;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiMonitoringOverview;

/// <summary>
/// Handles requests to retrieve API request metrics grouped by time bucket.
/// </summary>
public sealed class GetApiMonitoringOverviewQueryHandler(IMonitoringMetricsService monitoringMetricsService)
    : IRequestHandler<GetApiMonitoringOverviewQuery, ApiMonitoringOverviewDto>
{
    public async Task<ApiMonitoringOverviewDto> Handle(
        GetApiMonitoringOverviewQuery request,
        CancellationToken cancellationToken
    )
    {
        return await monitoringMetricsService.GetMonitoringOverviewAsync(
            request.StartUtc,
            request.EndUtc,
            cancellationToken
        );
    }
}
