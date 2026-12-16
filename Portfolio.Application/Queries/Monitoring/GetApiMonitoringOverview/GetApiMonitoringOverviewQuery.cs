using MediatR;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiMonitoringOverview;

/// <summary>
/// Retrieves API request metrics grouped by time bucket within the specified UTC date range.
/// </summary>
public sealed record GetApiMonitoringOverviewQuery(DateTime StartUtc, DateTime EndUtc)
    : IRequest<ApiMonitoringOverviewDto>;
