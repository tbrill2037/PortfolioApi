using MediatR;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Application.Queries.Monitoring.GetApiStatusCodeDistribution;

/// <summary>
/// Retrieves API request distribution grouped by HTTP status code within the specified UTC date range.
/// </summary>
public sealed record GetApiStatusCodeDistributionQuery(DateTime StartUtc, DateTime EndUtc)
    : IRequest<IReadOnlyList<ApiStatusCodeDistributionDto>>;
