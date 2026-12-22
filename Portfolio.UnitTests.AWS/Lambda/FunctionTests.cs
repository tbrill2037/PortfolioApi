using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Interfaces.Execution;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Serialization;
using Portfolio.Domain.Enums.Email;
using Portfolio.EmailWorker;
using Portfolio.Infra.AWS.Configuration;
using Portfolio.Infra.AWS.Services.Lambda;
using Portfolio.Infra.Configuration;

namespace Portfolio.UnitTests.AWS.Lambda;

public sealed class FunctionTests
{
    private readonly Mock<IEmailProcessor> emailProcessor = new();
    private readonly Mock<IMetricsRecorder> metricsRecorder = new();

    private Function CreateFunction()
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddSingleton(
            Options.Create(
                new SqsOptions
                {
                    EmailQueueUrl = "https://sqs.us-east-1.amazonaws.com/123456789012/email-queue",
                    OutboxQueueUrl = "https://sqs.us-east-1.amazonaws.com/123456789012/outbox-queue",
                    OutboxDeadLetterQueueUrl =
                        "https://sqs.us-east-1.amazonaws.com/123456789012/outbox-dead-letter-queue",
                    EmailDeadLetterQueueUrl =
                        "https://sqs.us-east-1.amazonaws.com/123456789012/email-dead-letter-queue",
                    EmailEventQueueUrl = "https://sqs.us-east-1.amazonaws.com/123456789012/event-queue",
                }
            )
        );

        var lambdaOptions = Options.Create(
            new LambdaOptions
            {
                DevelopmentFallbackTime = "00:05:00",
                EmailOutboxProcessingBuffer = "00:00:10",
                EmailProcessingBuffer = "00:00:10",
                EventProcessingBuffer = "00:00:10",
                DlqProcessingBuffer = "00:00:10",
            }
        );

        var environmentOptions = Options.Create(new EnvironmentOptions { IsDevelopment = false });

        // Register options with DI
        services.AddSingleton<IOptions<LambdaOptions>>(lambdaOptions);
        services.AddSingleton<IOptions<EnvironmentOptions>>(environmentOptions);

        var timeoutProvider = new LambdaExecutionTimeoutProvider(lambdaOptions, environmentOptions);

        services.AddSingleton<IExecutionTimeoutProvider>(timeoutProvider);
        services.AddSingleton<IMetricsRecorder>(metricsRecorder.Object);
        services.AddScoped<IEmailProcessor>(_ => emailProcessor.Object);

        return new Function(services.BuildServiceProvider());
    }

    [Fact]
    public async Task FunctionHandler_ShouldRecordFailureMetricWhenPermanentFailureIsRecorded()
    {
        // Arrange
        var function = CreateFunction();
        var email = CreateEmail();

        emailProcessor
            .Setup(x =>
                x.ProcessAsync(It.Is<EmailMessage>(message => message.Id == email.Id), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(new EmailProcessResultModel { Result = EmailProcessResult.PermanentFailure });

        // Act
        var response = await function.FunctionHandler(CreateSqsEvent(email), CreateLambdaContext());

        // Assert
        metricsRecorder.Verify(x => x.EmailFailed(), Times.Once);
        Assert.Empty(response.BatchItemFailures);
    }

    [Fact]
    public async Task FunctionHandler_ShouldNotRecordFailureMetricWhenPermanentFailureIsNotRecorded()
    {
        // Arrange
        var function = CreateFunction();
        var email = CreateEmail();

        emailProcessor
            .Setup(x =>
                x.ProcessAsync(It.Is<EmailMessage>(message => message.Id == email.Id), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(new EmailProcessResultModel { Result = EmailProcessResult.PermanentFailureNotRecorded });

        // Act
        var response = await function.FunctionHandler(CreateSqsEvent(email), CreateLambdaContext());

        // Assert
        metricsRecorder.Verify(x => x.EmailFailed(), Times.Never);
        Assert.Single(response.BatchItemFailures);
    }

    private static EmailMessage CreateEmail()
    {
        return new EmailMessage
        {
            Id = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(Address: "", DisplayName: ""),
            SenderEmail = new EmailAddress(Address: "", DisplayName: ""),
            Subject = "",
            TemplatePath = "",
            Resources = [],
        };
    }

    private static SQSEvent CreateSqsEvent(EmailMessage email)
    {
        return new SQSEvent
        {
            Records =
            [
                new SQSEvent.SQSMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    Body = JsonSerializer.Serialize(email, JsonSerializerOptionsDefaults.Default),
                    Attributes = new Dictionary<string, string>
                    {
                        ["ApproximateReceiveCount"] = "1",
                        ["SentTimestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
                        ["ApproximateFirstReceiveTimestamp"] = DateTimeOffset
                            .UtcNow.ToUnixTimeMilliseconds()
                            .ToString(),
                    },
                },
            ],
        };
    }

    private static ILambdaContext CreateLambdaContext()
    {
        var context = new Mock<ILambdaContext>();

        context.SetupGet(x => x.FunctionName).Returns("Portfolio.EmailWorker");
        context.SetupGet(x => x.AwsRequestId).Returns(Guid.NewGuid().ToString());
        context.SetupGet(x => x.RemainingTime).Returns(TimeSpan.FromMinutes(1));

        return context.Object;
    }
}
