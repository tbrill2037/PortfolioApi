using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Portfolio.Infra.Configuration.Security;
using Portfolio.Infra.Services.Security;
using Xunit;

namespace Portfolio.UnitTests.Security;

public sealed class TurnstileValidatorTests
{
    private const string VerificationSite = "https://challenges.cloudflare.com/turnstile/v0/siteverify";

    private const string SecretKey = "test-secret";
    private const string Hostname = "tonybrill.dev";

    private static TurnstileValidator CreateValidator(HttpClient httpClient, string[]? allowedHostnames = null)
    {
        var options = Options.Create(
            new TurnstileOptions
            {
                SecretKey = SecretKey,
                VerificationSite = VerificationSite,
                AllowedHostnames = allowedHostnames ?? [Hostname],
            }
        );

        return new TurnstileValidator(httpClient, options);
    }

    private static Mock<HttpMessageHandler> CreateHandler(HttpResponseMessage response)
    {
        var handler = new Mock<HttpMessageHandler>();

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(response);

        return handler;
    }

    [Fact]
    public async Task ValidateAsync_WhenCloudflareRejectsToken_ReturnsFalse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = false,
                    hostname = Hostname,
                    action = "contact",
                }
            ),
        };

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync("invalid-token", "contact", cancellationToken);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WhenActionDoesNotMatch_ReturnsFalse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = true,
                    hostname = Hostname,
                    action = "newsletter",
                }
            ),
        };

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync("valid-token", "contact", cancellationToken);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameIsNotAllowed_ReturnsFalse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = true,
                    hostname = "malicious.example",
                    action = "contact",
                }
            ),
        };

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync("valid-token", "contact", cancellationToken);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WhenTokenIsValid_ReturnsTrue()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = true,
                    hostname = Hostname,
                    action = "contact",
                }
            ),
        };

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync("valid-token", "contact", cancellationToken);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WhenCloudflareReturnsHttpError_ThrowsHttpRequestException()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.InternalServerError);

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var act = async () => await validator.ValidateAsync("valid-token", "contact", cancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task ValidateAsync_WhenTokenIsEmptyOrWhitespace_ReturnsFalseWithoutHttpRequest(string token)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var handlerMock = CreateHandler(new HttpResponseMessage(HttpStatusCode.OK));

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync(token, "contact", cancellationToken);

        result.Should().BeFalse();

        handlerMock
            .Protected()
            .Verify("SendAsync", Times.Never(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameDiffersByCase_ReturnsTrue()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = true,
                    hostname = "TONYBRILL.DEV",
                    action = "contact",
                }
            ),
        };

        var handlerMock = CreateHandler(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        var result = await validator.ValidateAsync("valid-token", "contact", cancellationToken);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_SendsCorrectVerificationRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        const string token = "test-turnstile-token";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new
                {
                    success = true,
                    hostname = Hostname,
                    action = "contact",
                }
            ),
        };

        HttpRequestMessage? capturedRequest = null;

        var handlerMock = new Mock<HttpMessageHandler>();

        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .Callback<HttpRequestMessage, CancellationToken>((request, _) => capturedRequest = request)
            .ReturnsAsync(response);

        using var handler = handlerMock.Object;
        using var httpClient = new HttpClient(handler);

        var validator = CreateValidator(httpClient);

        await validator.ValidateAsync(token, "contact", cancellationToken);

        capturedRequest.Should().NotBeNull();
        capturedRequest!.Method.Should().Be(HttpMethod.Post);
        capturedRequest.RequestUri!.ToString().Should().Be(VerificationSite);

        var payload = await capturedRequest.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);

        payload.GetProperty("secret").GetString().Should().Be(SecretKey);
        payload.GetProperty("response").GetString().Should().Be(token);
    }
}
