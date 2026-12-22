using MediatR;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiStatusCodeDistribution;

/// <summary>
/// Handles requests to retrieve API request distribution grouped by HTTP status code.
/// </summary>
public sealed class GetApiStatusCodeDistributionQueryHandler(IMonitoringMetricsService monitoringMetricsService)
    : IRequestHandler<GetApiStatusCodeDistributionQuery, IReadOnlyList<ApiStatusCodeDistributionDto>>
{
    public async Task<IReadOnlyList<ApiStatusCodeDistributionDto>> Handle(
        GetApiStatusCodeDistributionQuery request,
        CancellationToken cancellationToken
    )
    {
        return await monitoringMetricsService.GetStatusCodeDistributionAsync(
            request.StartUtc,
            request.EndUtc,
            cancellationToken
        );
    }
}
