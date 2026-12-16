using Microsoft.Extensions.Caching.Memory;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Dtos.Monitoring;

namespace Portfolio.Infra.Services.Monitoring;

/// <summary>
/// Retrieves and aggregates API request metrics for monitoring dashboards.
/// </summary>
public sealed class MonitoringMetricsService(IMonitoringMetricsRepository repository, IMemoryCache memoryCache)
    : IMonitoringMetricsService
{
    public async Task<ApiMonitoringOverviewDto> GetMonitoringOverviewAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"monitoring:overview:{startUtc:O}:{endUtc:O}";

        return await memoryCache.GetOrCreateAsync(
            cacheKey,
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);

                var metrics = await repository.GetApiRequestMetricsAsync(
                    startUtc,
                    endUtc,
                    cancellationToken);

                var requests = metrics
                    .GroupBy(x => x.TimeBucketUtc)
                    .OrderBy(x => x.Key)
                    .Select(group =>
                    {
                        var requestCount = group.Sum(x => x.RequestCount);
                        var totalDurationMs = group.Sum(x => x.TotalDurationMs);

                        return new ApiRequestMetricDataPointDto(
                            group.Key,
                            requestCount,
                            totalDurationMs / requestCount,
                            group.Min(x => x.MinDurationMs),
                            group.Max(x => x.MaxDurationMs));
                    })
                    .ToList();

                var statusCodes = metrics
                    .GroupBy(x => x.StatusCode)
                    .OrderBy(x => x.Key)
                    .Select(group => new ApiStatusCodeDistributionDto(
                        group.Key,
                        group.Sum(x => x.RequestCount)))
                    .ToList();

                var routes = metrics
                    .GroupBy(x => x.Route)
                    .OrderByDescending(x => x.Sum(metric => metric.RequestCount))
                    .Select(group =>
                    {
                        var requestCount = group.Sum(x => x.RequestCount);
                        var totalDurationMs = group.Sum(x => x.TotalDurationMs);

                        return new ApiRouteMetricDto(
                            group.Key,
                            requestCount,
                            totalDurationMs / requestCount);
                    })
                    .ToList();

                return new ApiMonitoringOverviewDto(
                    requests,
                    statusCodes,
                    routes,
                    DateTime.UtcNow);
            }) ?? new ApiMonitoringOverviewDto([], [], [], DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<ApiRequestMetricDataPointDto>> GetRequestTimeSeriesAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"monitoring:requests:{startUtc:O}:{endUtc:O}";

        return await memoryCache.GetOrCreateAsync(
            cacheKey,
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);

                var metrics = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

                return metrics
                    .GroupBy(x => x.TimeBucketUtc)
                    .OrderBy(x => x.Key)
                    .Select(group =>
                    {
                        var requestCount = group.Sum(x => x.RequestCount);
                        var totalDurationMs = group.Sum(x => x.TotalDurationMs);

                        return new ApiRequestMetricDataPointDto(
                            group.Key,
                            requestCount,
                            totalDurationMs / requestCount,
                            group.Min(x => x.MinDurationMs),
                            group.Max(x => x.MaxDurationMs));
                    })
                    .ToList();
            }) ?? [];
    }

    public async Task<IReadOnlyList<ApiStatusCodeDistributionDto>> GetStatusCodeDistributionAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"monitoring:status-codes:{startUtc:O}:{endUtc:O}";

        return await memoryCache.GetOrCreateAsync(
            cacheKey,
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);

                var metrics = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

                return metrics
                    .GroupBy(x => x.StatusCode)
                    .OrderBy(x => x.Key)
                    .Select(group => new ApiStatusCodeDistributionDto(
                        group.Key,
                        group.Sum(x => x.RequestCount)))
                    .ToList();
            }) ?? [];
    }

    public async Task<IReadOnlyList<ApiRouteMetricDto>> GetRouteMetricsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"monitoring:routes:{startUtc:O}:{endUtc:O}";

        return await memoryCache.GetOrCreateAsync(
            cacheKey,
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);

                var metrics = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

                return metrics
                    .GroupBy(x => x.Route)
                    .OrderByDescending(x => x.Sum(metric => metric.RequestCount))
                    .Select(group =>
                    {
                        var requestCount = group.Sum(x => x.RequestCount);
                        var totalDurationMs = group.Sum(x => x.TotalDurationMs);

                        return new ApiRouteMetricDto(group.Key, requestCount, totalDurationMs / requestCount);
                    })
                    .ToList();
            }) ?? [];
    }
}
