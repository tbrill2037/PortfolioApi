using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Dtos.Monitoring;
using Portfolio.Application.Queries.Monitoring.GetApiMonitoringOverview;
using Portfolio.Application.Queries.Monitoring.GetApiRequestTimeSeries;
using Portfolio.Application.Queries.Monitoring.GetApiRouteMetrics;
using Portfolio.Application.Queries.Monitoring.GetApiStatusCodeDistribution;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Provides API monitoring metrics.
/// </summary>
[Route("monitoring")]
[ApiController]
[EnableRateLimiting("MonitoringRequestPolicy")]
public sealed class MonitoringController(IMediator mediator) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType(typeof(ApiMonitoringOverviewDto), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<IActionResult> GetMonitoringOverview(
        [FromQuery] GetApiMonitoringOverviewQuery query,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("requests")]
    [ProducesResponseType(
        typeof(IReadOnlyList<ApiRequestMetricDataPointDto>),
        StatusCodes.Status200OK,
        "application/json"
    )]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<IActionResult> GetRequestTimeSeries(
        [FromQuery] GetApiRequestTimeSeriesQuery query,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("status-codes")]
    [ProducesResponseType(
        typeof(IReadOnlyList<ApiStatusCodeDistributionDto>),
        StatusCodes.Status200OK,
        "application/json"
    )]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<IActionResult> GetStatusCodeDistribution(
        [FromQuery] GetApiStatusCodeDistributionQuery query,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("routes")]
    [ProducesResponseType(typeof(IReadOnlyList<ApiRouteMetricDto>), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<IActionResult> GetRouteMetrics(
        [FromQuery] GetApiRouteMetricsQuery query,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }
}
