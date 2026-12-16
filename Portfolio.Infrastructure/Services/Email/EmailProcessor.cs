using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Processes email messages through composition, throttling, provider delivery, and status tracking.
/// </summary>
public sealed class EmailProcessor(
    IEmailRepository emailRepository,
    IEmailComposer composer,
    IEmailSender sender,
    IEmailQuotaService quotaService,
    IEmailRateLimiter rateLimiter,
    IEmailProviderRateLimiter providerRateLimiter,
    IMetricsRecorder metricsRecorder,
    ILogger<EmailProcessor> logger)
    : IEmailProcessor
{
    private static readonly TimeSpan ProcessingLockDuration = TimeSpan.FromMinutes(5);

    public async Task<EmailProcessResultModel> ProcessAsync(
        EmailMessage email,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            [LoggingProperties.Operation] = LoggingOperations.ProcessEmail
        });

        var lockResult = await emailRepository.TryAcquireProcessingLockAsync(
            email.Id,
            DateTime.UtcNow.Add(ProcessingLockDuration),
            cancellationToken);

        if (!lockResult.Acquired)
        {
            switch (lockResult.FailureReason)
            {
                case ProcessingLockFailureReason.AlreadyLocked:

                    logger.LogInformation(
                        "{EventName} | Email already processing. ExistingLockUntilUtc={ExistingLockUntilUtc}",
                        EmailLogEvents.Processor.AlreadyProcessing,
                        lockResult.ExistingLockUntilUtc);

                    return new EmailProcessResultModel
                    {
                        Result = EmailProcessResult.Locked,
                        CorrelationId = email.CorrelationId
                    };

                case ProcessingLockFailureReason.AlreadyCompleted:

                    logger.LogInformation(
                        "{EventName} | Email already completed.",
                        EmailLogEvents.Processor.AlreadyProcessed);

                    return new EmailProcessResultModel
                    {
                        Result = EmailProcessResult.AlreadyProcessed,
                        CorrelationId = email.CorrelationId
                    };

                case ProcessingLockFailureReason.NotFound:

                    logger.LogInformation(
                        "{EventName} | Email record no longer exists. EmailId={EmailId}",
                        EmailLogEvents.Processor.NotFound,
                        email.Id);

                    return new EmailProcessResultModel
                    {
                        Result = EmailProcessResult.NotFound,
                        CorrelationId = email.CorrelationId
                    };
            }
        }

        logger.LogInformation(
            "{EventName} | Email processing lock acquired. EmailId={EmailId}, LockDurationSeconds={LockDurationSeconds}",
            EmailLogEvents.Processor.LockAcquired,
            email.Id,
            ProcessingLockDuration.TotalSeconds);

        var lockToken = lockResult.Token
            ?? throw new InvalidOperationException("Processing lock acquired without token.");

        try
        {
            var content = await composer.ComposeAsync(email, cancellationToken);

            await quotaService.CheckAsync(cancellationToken);
            await rateLimiter.WaitAsync(cancellationToken);
            await providerRateLimiter.WaitAsync(cancellationToken);

            var providerMessageId = await sender.SendAsync(
                email,
                content.HtmlBody,
                content.TextBody,
                cancellationToken);

            // Record the email as successfully submitted to the email provider.
            metricsRecorder.EmailDispatched();

            var sent = await emailRepository.MarkSentAsync(
                email.Id,
                lockToken,
                providerMessageId,
                cancellationToken);

            if (!sent)
            {
                throw new InvalidOperationException("Lost processing lock while marking email sent.");
            }

            logger.LogInformation(
                "{EventName} | Email sent successfully. EmailId={EmailId}, ProviderMessageId={ProviderMessageId}",
                EmailLogEvents.Processor.Sent,
                email.Id,
                providerMessageId);

            return new EmailProcessResultModel
            {
                Result = EmailProcessResult.Sent,
                CorrelationId = email.CorrelationId,
                ProviderMessageId = providerMessageId
            };
        }
        catch (EmailTemplateNotFoundException ex)
        {
            var failed = await emailRepository.MarkFailedAsync(
                email.Id,
                lockToken,
                ex.Message,
                cancellationToken);

            if (!failed)
            {
                logger.LogWarning(
                    "{EventName} | Lost processing lock while marking email failed.",
                    EmailLogEvents.Processor.LockLost);
            }

            return new EmailProcessResultModel
            {
                Result = failed
                    ? EmailProcessResult.PermanentFailure
                    : EmailProcessResult.PermanentFailureNotRecorded,
                CorrelationId = email.CorrelationId,
                ErrorMessage = ex.Message
            };
        }
        catch (InvalidTemplateModelException ex)
        {
            var failed = await emailRepository.MarkFailedAsync(
                email.Id,
                lockToken,
                ex.Message,
                cancellationToken);

            if (!failed)
            {
                logger.LogWarning(
                    "{EventName} | Lost processing lock while marking email failed.",
                    EmailLogEvents.Processor.LockLost);
            }

            return new EmailProcessResultModel
            {
                Result = failed
                    ? EmailProcessResult.PermanentFailure
                    : EmailProcessResult.PermanentFailureNotRecorded,
                CorrelationId = email.CorrelationId,
                ErrorMessage = ex.Message
            };
        }
        catch (OperationCanceledException)
        {
            await emailRepository.ReleaseProcessingLockAsync(
                email.Id,
                lockToken,
                CancellationToken.None);

            throw;
        }
        catch (HttpRequestException ex)
        {
            await RecordRetryFailureAsync(
                email,
                lockToken,
                ex,
                cancellationToken);

            return new EmailProcessResultModel
            {
                Result = EmailProcessResult.RetryableFailure,
                CorrelationId = email.CorrelationId
            };
        }
        catch (Exception ex)
        {
            await RecordRetryFailureAsync(
                email,
                lockToken,
                ex,
                cancellationToken);

            throw;
        }
        finally
        {
            logger.LogInformation(
                "{EventName} | Email processing finished. DurationMs={DurationMs}",
                EmailLogEvents.Processor.Completed,
                stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Records a failed processing attempt and releases the processing lock.
    /// </summary>
    private async Task RecordRetryFailureAsync(
        EmailMessage email,
        Guid lockToken,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var recorded = await emailRepository.RecordFailedAttemptAsync(
            email.Id,
            lockToken,
            exception.Message,
            cancellationToken);

        if (!recorded)
        {
            logger.LogWarning(
                "{EventName} | Lost processing lock while recording retry failure.",
                EmailLogEvents.Processor.LockLost);
        }
    }
}
