using System.Diagnostics;
using Portfolio.Application.Common.Interfaces.Monitoring;

namespace Portfolio.Api.Middleware;

/// <summary>
/// Middleware that records API request metrics, including route, HTTP method, response status code, and request duration.
/// </summary>
public sealed class ApiRequestMetricsMiddleware(RequestDelegate next, ILogger<ApiRequestMetricsMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IMonitoringMetricsRecorder metricsRecorder)
    {
        var timestampUtc = DateTime.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();

            if (
                context.GetEndpoint() is RouteEndpoint endpoint
                && endpoint.RoutePattern.RawText is { } route
                && !context.Request.Path.StartsWithSegments("/scalar")
                && !context.Request.Path.StartsWithSegments("/openapi")
            )
            {
                try
                {
                    await metricsRecorder.RecordApiRequestAsync(
                        route,
                        context.Request.Method,
                        context.Response.StatusCode,
                        stopwatch.Elapsed.TotalMilliseconds,
                        timestampUtc,
                        CancellationToken.None
                    );
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Failed to record API request metrics for {Route}.", route);
                }
            }
        }
    }
}
