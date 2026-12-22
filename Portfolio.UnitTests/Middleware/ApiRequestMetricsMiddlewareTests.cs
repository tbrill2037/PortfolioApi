using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;
using Moq;
using Portfolio.Api.Middleware;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Xunit;

namespace Portfolio.UnitTests.Middleware;

public sealed class ApiRequestMetricsMiddlewareTests
{
    private readonly Mock<IMonitoringMetricsRecorder> metricsRecorder = new();
    private readonly Mock<ILogger<ApiRequestMetricsMiddleware>> logger = new();

    [Fact]
    public async Task InvokeAsync_ShouldRecordApiRequestMetrics()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/email/contact", "POST");
        context.RequestAborted = cancellationToken;

        context.Response.StatusCode = StatusCodes.Status202Accepted;

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    "/email/contact",
                    "POST",
                    StatusCodes.Status202Accepted,
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    [Theory]
    [InlineData("/scalar")]
    [InlineData("/scalar/v1")]
    [InlineData("/openapi")]
    [InlineData("/openapi/v1.json")]
    public async Task InvokeAsync_ShouldNotRecordDocumentationRequests(string path)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/documentation", "GET");
        context.RequestAborted = cancellationToken;
        context.Request.Path = path;

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task InvokeAsync_ShouldRecordActualResponseStatusCode()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/email/contact", "POST");
        context.RequestAborted = cancellationToken;

        RequestDelegate next = httpContext =>
        {
            httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return Task.CompletedTask;
        };

        var middleware = CreateMiddleware(next);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    "/email/contact",
                    "POST",
                    StatusCodes.Status429TooManyRequests,
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task InvokeAsync_ShouldRecordWhenNextThrows()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/email/contact", "POST");
        context.RequestAborted = cancellationToken;

        RequestDelegate next = _ => throw new InvalidOperationException("Endpoint failure.");

        var middleware = CreateMiddleware(next);

        // Act
        var act = () => middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();

        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    "/email/contact",
                    "POST",
                    It.IsAny<int>(),
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotFailRequestWhenRecordingFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/email/contact", "POST");
        context.RequestAborted = cancellationToken;

        context.Response.StatusCode = StatusCodes.Status202Accepted;

        metricsRecorder
            .Setup(x =>
                x.RecordApiRequestAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Database unavailable."));

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status202Accepted);

        logger.Verify(
            x =>
                x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>(
                        (state, _) => state.ToString()!.Contains("Failed to record API request metrics")
                    ),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotRecordWhenEndpointIsNotRouteEndpoint()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = new DefaultHttpContext();
        context.RequestAborted = cancellationToken;

        context.SetEndpoint(
            new Endpoint(_ => Task.CompletedTask, EndpointMetadataCollection.Empty, "Non-route endpoint")
        );

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task InvokeAsync_ShouldRecordRouteTemplateInsteadOfRequestPath()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var context = CreateContext("/api/users/{id}", "GET");
        context.RequestAborted = cancellationToken;

        context.Request.Path = "/api/users/123";

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context, metricsRecorder.Object);

        // Assert
        metricsRecorder.Verify(
            x =>
                x.RecordApiRequestAsync(
                    "/api/users/{id}",
                    "GET",
                    StatusCodes.Status200OK,
                    It.IsAny<double>(),
                    It.IsAny<DateTime>(),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    private static DefaultHttpContext CreateContext(string route, string method)
    {
        var context = new DefaultHttpContext();

        var endpoint = new RouteEndpoint(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse(route),
            0,
            EndpointMetadataCollection.Empty,
            route
        );

        context.SetEndpoint(endpoint);
        context.Request.Method = method;

        return context;
    }

    private ApiRequestMetricsMiddleware CreateMiddleware(RequestDelegate next)
    {
        return new ApiRequestMetricsMiddleware(next, logger.Object);
    }
}
