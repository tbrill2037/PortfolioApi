using MediatR;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiRequestTimeSeries;

/// <summary>
/// Retrieves API request metrics grouped by time bucket within the specified UTC date range.
/// </summary>
public sealed record GetApiRequestTimeSeriesQuery(DateTime StartUtc, DateTime EndUtc)
    : IRequest<IReadOnlyList<ApiRequestMetricDataPointDto>>;
