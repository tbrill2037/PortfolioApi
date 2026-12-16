using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Domain.Entities.Monitoring;
using Portfolio.Infra.Services.Monitoring;
using Xunit;

namespace Portfolio.UnitTests.Monitoring;

public sealed class MonitoringMetricsServiceTests
{
    private readonly Mock<IMonitoringMetricsRepository> repository = new();

    [Fact]
    public async Task GetRequestTimeSeriesAsync_ShouldGroupMetricsByMinuteAndCalculateAggregates()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var firstBucket = new DateTime(2026, 12, 12, 17, 23, 0, DateTimeKind.Utc);
        var secondBucket = firstBucket.AddMinutes(1);
        var endUtc = secondBucket.AddMinutes(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(firstBucket, "/email/contact", "POST", 202, 2, 100, 20, 80),
            CreateMetric(firstBucket, "/health", "GET", 200, 3, 300, 30, 150),
            CreateMetric(secondBucket, "/health", "GET", 200, 1, 50, 50, 50)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(firstBucket, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var result = await service.GetRequestTimeSeriesAsync(firstBucket, endUtc, cancellationToken);

        // Assert
        result.Should().HaveCount(2);

        result[0].TimeBucketUtc.Should().Be(firstBucket);
        result[0].RequestCount.Should().Be(5);
        result[0].AverageDurationMs.Should().Be(80);
        result[0].MinDurationMs.Should().Be(20);
        result[0].MaxDurationMs.Should().Be(150);

        result[1].TimeBucketUtc.Should().Be(secondBucket);
        result[1].RequestCount.Should().Be(1);
        result[1].AverageDurationMs.Should().Be(50);
        result[1].MinDurationMs.Should().Be(50);
        result[1].MaxDurationMs.Should().Be(50);
    }

    [Fact]
    public async Task GetRequestTimeSeriesAsync_ShouldReturnEmptyCollectionWhenNoMetricsExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        var result = await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRequestTimeSeriesAsync_ShouldPassDateRangeAndCancellationTokenToRepository()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetRequestTimeSeriesAsync_ShouldReturnCachedResultWithoutQueryingRepositoryAgain()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(startUtc, "/health", "GET", 200, 5, 50, 5, 15)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var firstResult = await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);
        var secondResult = await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);

        // Assert
        secondResult.Should().BeSameAs(firstResult);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetRequestTimeSeriesAsync_ShouldQueryRepositoryForDifferentDateRanges()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);
        var nextStartUtc = endUtc;
        var nextEndUtc = nextStartUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(nextStartUtc, nextEndUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);
        await service.GetRequestTimeSeriesAsync(nextStartUtc, nextEndUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(nextStartUtc, nextEndUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetStatusCodeDistributionAsync_ShouldUseSeparateCacheEntry()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);
        await service.GetStatusCodeDistributionAsync(startUtc, endUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Exactly(2));
    }

    [Fact]
    public async Task GetRouteMetricsAsync_ShouldUseSeparateCacheEntry()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);
        await service.GetRouteMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Exactly(2));
    }

    [Fact]
    public async Task GetStatusCodeDistributionAsync_ShouldGroupMetricsByStatusCodeAndSumRequestCounts()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(startUtc, "/health", "GET", 200, 5, 50, 5, 15),
            CreateMetric(startUtc, "/email/contact", "POST", 202, 3, 300, 50, 150),
            CreateMetric(startUtc.AddMinutes(1), "/email/contact", "POST", 202, 2, 200, 75, 125),
            CreateMetric(startUtc.AddMinutes(2), "/email/contact", "POST", 429, 4, 40, 5, 15),
            CreateMetric(startUtc.AddMinutes(3), "/health", "GET", 200, 2, 20, 5, 15)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var result = await service.GetStatusCodeDistributionAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Should().HaveCount(3);

        result[0].StatusCode.Should().Be(200);
        result[0].RequestCount.Should().Be(7);

        result[1].StatusCode.Should().Be(202);
        result[1].RequestCount.Should().Be(5);

        result[2].StatusCode.Should().Be(429);
        result[2].RequestCount.Should().Be(4);
    }

    [Fact]
    public async Task GetStatusCodeDistributionAsync_ShouldReturnEmptyCollectionWhenNoMetricsExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        var result = await service.GetStatusCodeDistributionAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRouteMetricsAsync_ShouldGroupMetricsByRouteAndCalculateWeightedAverageDuration()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(startUtc, "/health", "GET", 200, 5, 50, 5, 15),
            CreateMetric(startUtc, "/email/contact", "POST", 202, 2, 100, 20, 80),
            CreateMetric(startUtc.AddMinutes(1), "/email/contact", "POST", 202, 3, 300, 30, 150),
            CreateMetric(startUtc.AddMinutes(2), "/email/contact", "POST", 429, 1, 10, 10, 10),
            CreateMetric(startUtc.AddMinutes(3), "/users", "GET", 200, 2, 400, 100, 300)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var result = await service.GetRouteMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Should().HaveCount(3);

        result[0].Route.Should().Be("/email/contact");
        result[0].RequestCount.Should().Be(6);
        result[0].AverageDurationMs.Should().BeApproximately(410.0 / 6, 0.0001);

        result[1].Route.Should().Be("/health");
        result[1].RequestCount.Should().Be(5);
        result[1].AverageDurationMs.Should().Be(10);

        result[2].Route.Should().Be("/users");
        result[2].RequestCount.Should().Be(2);
        result[2].AverageDurationMs.Should().Be(200);
    }

    [Fact]
    public async Task GetRouteMetricsAsync_ShouldReturnEmptyCollectionWhenNoMetricsExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        var result = await service.GetRouteMetricsAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMonitoringOverviewAsync_ShouldAggregateAllMetricsUsingSingleRepositoryQuery()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(startUtc, "/health", "GET", 200, 5, 50, 5, 15),
            CreateMetric(startUtc, "/email/contact", "POST", 202, 2, 100, 20, 80),
            CreateMetric(startUtc.AddMinutes(1), "/email/contact", "POST", 202, 3, 300, 30, 150),
            CreateMetric(startUtc.AddMinutes(2), "/email/contact", "POST", 429, 1, 10, 10, 10)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var result = await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Requests.Should().HaveCount(3);
        result.StatusCodes.Should().HaveCount(3);
        result.Routes.Should().HaveCount(2);

        result.Requests[0].RequestCount.Should().Be(7);
        result.Requests[0].AverageDurationMs.Should().BeApproximately(150.0 / 7, 0.0001);

        result.StatusCodes[0].StatusCode.Should().Be(200);
        result.StatusCodes[0].RequestCount.Should().Be(5);

        result.Routes[0].Route.Should().Be("/email/contact");
        result.Routes[0].RequestCount.Should().Be(6);
        result.Routes[0].AverageDurationMs.Should().Be(410.0 / 6);

        result.GeneratedAtUtc.Kind.Should().Be(DateTimeKind.Utc);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetMonitoringOverviewAsync_ShouldReturnEmptyCollectionsWhenNoMetricsExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        var result = await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);

        // Assert
        result.Requests.Should().BeEmpty();
        result.StatusCodes.Should().BeEmpty();
        result.Routes.Should().BeEmpty();
        result.GeneratedAtUtc.Kind.Should().Be(DateTimeKind.Utc);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetMonitoringOverviewAsync_ShouldReturnCachedResultWithoutQueryingRepositoryAgain()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        var metrics = new List<ApiRequestMetricEntity>
        {
            CreateMetric(startUtc, "/health", "GET", 200, 5, 50, 5, 15)
        };

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync(metrics);

        var service = CreateService();

        // Act
        var firstResult = await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);
        var secondResult = await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);

        // Assert
        secondResult.Should().BeSameAs(firstResult);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetMonitoringOverviewAsync_ShouldQueryRepositoryForDifferentDateRanges()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);
        var nextStartUtc = endUtc;
        var nextEndUtc = nextStartUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(nextStartUtc, nextEndUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);
        await service.GetMonitoringOverviewAsync(nextStartUtc, nextEndUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Once);

        repository.Verify(
            x => x.GetApiRequestMetricsAsync(nextStartUtc, nextEndUtc, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetMonitoringOverviewAsync_ShouldUseSeparateCacheEntry()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var startUtc = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var endUtc = startUtc.AddHours(1);

        repository
            .Setup(x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken))
            .ReturnsAsync([]);

        var service = CreateService();

        // Act
        await service.GetMonitoringOverviewAsync(startUtc, endUtc, cancellationToken);
        await service.GetRequestTimeSeriesAsync(startUtc, endUtc, cancellationToken);

        // Assert
        repository.Verify(
            x => x.GetApiRequestMetricsAsync(startUtc, endUtc, cancellationToken),
            Times.Exactly(2));
    }

    private MonitoringMetricsService CreateService()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());

        return new MonitoringMetricsService(repository.Object, cache);
    }

    private static ApiRequestMetricEntity CreateMetric(
        DateTime timestampUtc,
        string route,
        string method,
        int statusCode,
        long requestCount,
        double totalDurationMs,
        double minDurationMs,
        double maxDurationMs)
    {
        return new ApiRequestMetricEntity
        {
            TimeBucketUtc = timestampUtc,
            Route = route,
            Method = method,
            StatusCode = statusCode,
            RequestCount = requestCount,
            TotalDurationMs = totalDurationMs,
            MinDurationMs = minDurationMs,
            MaxDurationMs = maxDurationMs
        };
    }
}
