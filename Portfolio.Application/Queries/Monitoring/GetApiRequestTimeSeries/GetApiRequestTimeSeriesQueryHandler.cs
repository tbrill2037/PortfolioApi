using MediatR;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiRequestTimeSeries;

/// <summary>
/// Handles requests to retrieve API request metrics grouped by time bucket.
/// </summary>
public sealed class GetApiRequestTimeSeriesQueryHandler(IMonitoringMetricsService monitoringMetricsService)
    : IRequestHandler<GetApiRequestTimeSeriesQuery, IReadOnlyList<ApiRequestMetricDataPointDto>>
{
    public async Task<IReadOnlyList<ApiRequestMetricDataPointDto>> Handle(
        GetApiRequestTimeSeriesQuery request,
        CancellationToken cancellationToken
    )
    {
        return await monitoringMetricsService.GetRequestTimeSeriesAsync(
            request.StartUtc,
            request.EndUtc,
            cancellationToken
        );
    }
}
