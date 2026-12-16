using FluentAssertions;
using Moq;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Domain.Entities.Monitoring;
using Portfolio.Infra.Services.Monitoring;
using Xunit;

namespace Portfolio.UnitTests.Monitoring;

public sealed class MonitoringMetricsRecorderTests
{
    private readonly Mock<IMonitoringMetricsRepository> repository = new();

    [Fact]
    public async Task RecordApiRequestAsync_ShouldCreateMetricWithCorrectValues()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var timestampUtc = new DateTime(2026, 12, 12, 17, 23, 45, DateTimeKind.Utc);

        ApiRequestMetricEntity? capturedMetric = null;

        repository
            .Setup(x => x.UpsertApiRequestMetricAsync(
                It.IsAny<ApiRequestMetricEntity>(),
                It.IsAny<CancellationToken>()))
            .Callback<ApiRequestMetricEntity, CancellationToken>(
                (metric, _) => capturedMetric = metric)
            .Returns(Task.CompletedTask);

        var recorder = new MonitoringMetricsRecorder(repository.Object);

        // Act
        await recorder.RecordApiRequestAsync(
            "/email/contact",
            "POST",
            202,
            125.5,
            timestampUtc,
            cancellationToken);

        // Assert
        capturedMetric.Should().NotBeNull();
        capturedMetric!.Route.Should().Be("/email/contact");
        capturedMetric.Method.Should().Be("POST");
        capturedMetric.StatusCode.Should().Be(202);
        capturedMetric.RequestCount.Should().Be(1);
        capturedMetric.TotalDurationMs.Should().Be(125.5);
        capturedMetric.MinDurationMs.Should().Be(125.5);
        capturedMetric.MaxDurationMs.Should().Be(125.5);
    }

    [Fact]
    public async Task RecordApiRequestAsync_ShouldBucketTimestampToStartOfMinute()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var timestampUtc = new DateTime(2026, 12, 12, 17, 23, 45, DateTimeKind.Utc);

        ApiRequestMetricEntity? capturedMetric = null;

        repository
            .Setup(x => x.UpsertApiRequestMetricAsync(
                It.IsAny<ApiRequestMetricEntity>(),
                It.IsAny<CancellationToken>()))
            .Callback<ApiRequestMetricEntity, CancellationToken>(
                (metric, _) => capturedMetric = metric)
            .Returns(Task.CompletedTask);

        var recorder = new MonitoringMetricsRecorder(repository.Object);

        // Act
        await recorder.RecordApiRequestAsync(
            "/health",
            "GET",
            200,
            12.5,
            timestampUtc,
            cancellationToken);

        // Assert
        capturedMetric.Should().NotBeNull();
        capturedMetric!.TimeBucketUtc.Should().Be(new DateTime(2026, 12, 12, 17, 23, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task RecordApiRequestAsync_ShouldPassCancellationTokenToRepository()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        repository
            .Setup(x => x.UpsertApiRequestMetricAsync(
                It.IsAny<ApiRequestMetricEntity>(),
                cancellationToken))
            .Returns(Task.CompletedTask);

        var recorder = new MonitoringMetricsRecorder(repository.Object);

        // Act
        await recorder.RecordApiRequestAsync(
            "/health",
            "GET",
            200,
            12.5,
            DateTime.UtcNow,
            cancellationToken);

        // Assert
        repository.Verify(x => x.UpsertApiRequestMetricAsync(
            It.IsAny<ApiRequestMetricEntity>(),
            cancellationToken), Times.Once);
    }
}
