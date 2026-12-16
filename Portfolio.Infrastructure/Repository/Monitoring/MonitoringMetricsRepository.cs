using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Domain.Entities.Monitoring;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Monitoring;

/// <summary>
/// Provides PostgreSQL data access for inserting, updating, and retrieving aggregated API request metrics.
/// </summary>
public sealed class MonitoringMetricsRepository(ApplicationDbContext dbContext) : IMonitoringMetricsRepository
{
    public async Task UpsertApiRequestMetricAsync(ApiRequestMetricEntity metric, CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "ApiRequestMetrics"
            (
                "TimeBucketUtc",
                "Route",
                "Method",
                "StatusCode",
                "RequestCount",
                "TotalDurationMs",
                "MinDurationMs",
                "MaxDurationMs"
            )
            VALUES
            (
                {metric.TimeBucketUtc},
                {metric.Route},
                {metric.Method},
                {metric.StatusCode},
                {metric.RequestCount},
                {metric.TotalDurationMs},
                {metric.MinDurationMs},
                {metric.MaxDurationMs}
            )
            ON CONFLICT ("TimeBucketUtc", "Route", "Method", "StatusCode")
            DO UPDATE SET
                "RequestCount" = "ApiRequestMetrics"."RequestCount" + EXCLUDED."RequestCount",
                "TotalDurationMs" = "ApiRequestMetrics"."TotalDurationMs" + EXCLUDED."TotalDurationMs",
                "MinDurationMs" = LEAST("ApiRequestMetrics"."MinDurationMs", EXCLUDED."MinDurationMs"),
                "MaxDurationMs" = GREATEST("ApiRequestMetrics"."MaxDurationMs", EXCLUDED."MaxDurationMs");
            """,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ApiRequestMetricEntity>> GetApiRequestMetricsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        return await dbContext.ApiRequestMetrics
            .AsNoTracking()
            .Where(x =>
                x.TimeBucketUtc >= startUtc &&
                x.TimeBucketUtc < endUtc)
            .OrderBy(x => x.TimeBucketUtc)
            .ToListAsync(cancellationToken);
    }
}
