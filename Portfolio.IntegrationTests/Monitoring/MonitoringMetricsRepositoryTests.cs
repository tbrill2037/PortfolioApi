using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities.Monitoring;
using Portfolio.Infra.Repository.Monitoring;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Monitoring;

public sealed class MonitoringMetricsRepositoryTests(PostgreSqlFixtures fixture) : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldInsertNewMetric()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var metric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = new DateTime(2026, 12, 12, 17, 30, 0, DateTimeKind.Utc),
            Route = "/integration-test",
            Method = "GET",
            StatusCode = 200,
            RequestCount = 1,
            TotalDurationMs = 125.5,
            MinDurationMs = 125.5,
            MaxDurationMs = 125.5
        };

        // Act
        await repository.UpsertApiRequestMetricAsync(metric, cancellationToken);

        // Assert
        var savedMetric = await dbContext.ApiRequestMetrics
            .SingleAsync(
                x => x.TimeBucketUtc == metric.TimeBucketUtc &&
                     x.Route == metric.Route &&
                     x.Method == metric.Method &&
                     x.StatusCode == metric.StatusCode,
                cancellationToken);

        savedMetric.RequestCount.Should().Be(1);
        savedMetric.TotalDurationMs.Should().Be(125.5);
        savedMetric.MinDurationMs.Should().Be(125.5);
        savedMetric.MaxDurationMs.Should().Be(125.5);
    }

    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldAggregateExistingMetric()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var timestampUtc = new DateTime(2026, 12, 12, 17, 35, 0, DateTimeKind.Utc);

        var firstMetric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = "/integration-test-aggregate",
            Method = "GET",
            StatusCode = 200,
            RequestCount = 1,
            TotalDurationMs = 100,
            MinDurationMs = 100,
            MaxDurationMs = 100
        };

        var secondMetric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = "/integration-test-aggregate",
            Method = "GET",
            StatusCode = 200,
            RequestCount = 1,
            TotalDurationMs = 250,
            MinDurationMs = 250,
            MaxDurationMs = 250
        };

        // Act
        await repository.UpsertApiRequestMetricAsync(firstMetric, cancellationToken);
        await repository.UpsertApiRequestMetricAsync(secondMetric, cancellationToken);

        // Assert
        var savedMetric = await dbContext.ApiRequestMetrics
            .SingleAsync(
                x => x.TimeBucketUtc == timestampUtc &&
                     x.Route == "/integration-test-aggregate" &&
                     x.Method == "GET" &&
                     x.StatusCode == 200,
                cancellationToken);

        savedMetric.RequestCount.Should().Be(2);
        savedMetric.TotalDurationMs.Should().Be(350);
        savedMetric.MinDurationMs.Should().Be(100);
        savedMetric.MaxDurationMs.Should().Be(250);
    }

    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldKeepDifferentStatusCodesSeparate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var timestampUtc = new DateTime(2026, 12, 12, 17, 40, 0, DateTimeKind.Utc);

        var successMetric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = "/integration-test-status",
            Method = "GET",
            StatusCode = 200,
            RequestCount = 1,
            TotalDurationMs = 50,
            MinDurationMs = 50,
            MaxDurationMs = 50
        };

        var rateLimitedMetric = new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = "/integration-test-status",
            Method = "GET",
            StatusCode = 429,
            RequestCount = 1,
            TotalDurationMs = 10,
            MinDurationMs = 10,
            MaxDurationMs = 10
        };

        // Act
        await repository.UpsertApiRequestMetricAsync(successMetric, cancellationToken);
        await repository.UpsertApiRequestMetricAsync(rateLimitedMetric, cancellationToken);

        // Assert
        var savedMetrics = await dbContext.ApiRequestMetrics
            .Where(x => x.TimeBucketUtc == timestampUtc &&
                        x.Route == "/integration-test-status" &&
                        x.Method == "GET")
            .ToListAsync(cancellationToken);

        savedMetrics.Should().HaveCount(2);
        savedMetrics.Should().ContainSingle(x => x.StatusCode == 200);
        savedMetrics.Should().ContainSingle(x => x.StatusCode == 429);
    }

    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldKeepDifferentRoutesSeparate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var timestampUtc = new DateTime(2026, 12, 12, 17, 45, 0, DateTimeKind.Utc);

        var routes = new[] { "/integration-test/first", "/integration-test/second" };

        foreach (var route in routes)
        {
            await repository.UpsertApiRequestMetricAsync(
                new ApiRequestMetricEntity
                {
                    TimeBucketUtc = timestampUtc,
                    Route = route,
                    Method = "GET",
                    StatusCode = 200,
                    RequestCount = 1,
                    TotalDurationMs = 50,
                    MinDurationMs = 50,
                    MaxDurationMs = 50
                },
                cancellationToken);
        }

        // Act
        var savedMetrics = await dbContext.ApiRequestMetrics
            .Where(x => x.TimeBucketUtc == timestampUtc &&
                        routes.Contains(x.Route))
            .ToListAsync(cancellationToken);

        // Assert
        savedMetrics.Should().HaveCount(2);
        savedMetrics.Select(x => x.Route).Should()
            .BeEquivalentTo(routes);
    }

    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldKeepDifferentMethodsSeparate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var timestampUtc = new DateTime(2026, 12, 12, 17, 50, 0, DateTimeKind.Utc);

        var methods = new[] { "GET", "POST" };

        foreach (var method in methods)
        {
            await repository.UpsertApiRequestMetricAsync(
                new ApiRequestMetricEntity
                {
                    TimeBucketUtc = timestampUtc,
                    Route = "/integration-test-method",
                    Method = method,
                    StatusCode = 200,
                    RequestCount = 1,
                    TotalDurationMs = 50,
                    MinDurationMs = 50,
                    MaxDurationMs = 50
                },
                cancellationToken);
        }

        // Act
        var savedMetrics = await dbContext.ApiRequestMetrics
            .Where(x => x.TimeBucketUtc == timestampUtc &&
                        x.Route == "/integration-test-method")
            .ToListAsync(cancellationToken);

        // Assert
        savedMetrics.Should().HaveCount(2);
        savedMetrics.Select(x => x.Method).Should()
            .BeEquivalentTo(methods);
    }

    [Fact]
    public async Task UpsertApiRequestMetricAsync_ShouldPreserveAllConcurrentUpdates()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var timestampUtc = new DateTime(2026, 12, 12, 17, 55, 0, DateTimeKind.Utc);

        const int requestCount = 10;

        // Act
        var tasks = Enumerable.Range(0, requestCount)
            .Select(async i =>
            {
                await using var dbContext = fixture.CreateDbContext();
                var repository = new MonitoringMetricsRepository(dbContext);

                var durationMs = (i + 1) * 10;

                var metric = new ApiRequestMetricEntity
                {
                    TimeBucketUtc = timestampUtc,
                    Route = "/integration-test-concurrent",
                    Method = "GET",
                    StatusCode = 200,
                    RequestCount = 1,
                    TotalDurationMs = durationMs,
                    MinDurationMs = durationMs,
                    MaxDurationMs = durationMs
                };

                await repository.UpsertApiRequestMetricAsync(metric, cancellationToken);
            });

        await Task.WhenAll(tasks);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var savedMetric = await verificationContext.ApiRequestMetrics
            .SingleAsync(
                x => x.TimeBucketUtc == timestampUtc &&
                     x.Route == "/integration-test-concurrent" &&
                     x.Method == "GET" &&
                     x.StatusCode == 200,
                cancellationToken);

        savedMetric.RequestCount.Should().Be(requestCount);
        savedMetric.TotalDurationMs.Should().Be(550);
        savedMetric.MinDurationMs.Should().Be(10);
        savedMetric.MaxDurationMs.Should().Be(100);
    }


    [Fact]
    public async Task GetApiRequestMetricsAsync_ShouldReturnMetricsWithinDateRange()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var startUtc = new DateTime(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);
        var endUtc = new DateTime(2026, 12, 12, 19, 0, 0, DateTimeKind.Utc);

        var metrics = new[]
        {
            CreateMetric(startUtc, "/integration-test-query/first"),
            CreateMetric(startUtc.AddMinutes(30), "/integration-test-query/second"),
            CreateMetric(endUtc, "/integration-test-query/third")
        };

        await dbContext.ApiRequestMetrics.AddRangeAsync(metrics, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var results = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        results.Should().HaveCount(2);
        results.Select(x => x.Route).Should().BeEquivalentTo(
            "/integration-test-query/first",
            "/integration-test-query/second");
    }

    [Fact]
    public async Task GetApiRequestMetricsAsync_ShouldExcludeMetricsBeforeStartDate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var startUtc = new DateTime(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metric = CreateMetric(startUtc.AddMinutes(-1), "/integration-test-query-before");

        await dbContext.ApiRequestMetrics.AddAsync(metric, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var results = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        results.Should().BeEmpty();
    }

    [Fact]
    public async Task GetApiRequestMetricsAsync_ShouldExcludeMetricsAtEndDate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var startUtc = new DateTime(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metric = CreateMetric(endUtc, "/integration-test-query-end");

        await dbContext.ApiRequestMetrics.AddAsync(metric, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var results = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        results.Should().BeEmpty();
    }

    [Fact]
    public async Task GetApiRequestMetricsAsync_ShouldReturnMetricsInChronologicalOrder()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var startUtc = new DateTime(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new[]
        {
            CreateMetric(startUtc.AddMinutes(30), "/integration-test-query-order-third"),
            CreateMetric(startUtc, "/integration-test-query-order-first"),
            CreateMetric(startUtc.AddMinutes(15), "/integration-test-query-order-second")
        };

        await dbContext.ApiRequestMetrics.AddRangeAsync(metrics, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var results = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        results.Select(x => x.TimeBucketUtc).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetApiRequestMetricsAsync_ShouldReturnEmptyCollectionWhenNoMetricsMatch()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dbContext = fixture.CreateDbContext();

        var repository = new MonitoringMetricsRepository(dbContext);

        var startUtc = new DateTime(2026, 12, 12, 18, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        // Act
        var results = await repository.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        results.Should().BeEmpty();
    }

    private static ApiRequestMetricEntity CreateMetric(
        DateTime timestampUtc,
        string route)
    {
        return new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = route,
            Method = "GET",
            StatusCode = 200,
            RequestCount = 1,
            TotalDurationMs = 50,
            MinDurationMs = 50,
            MaxDurationMs = 50
        };
    }
}
