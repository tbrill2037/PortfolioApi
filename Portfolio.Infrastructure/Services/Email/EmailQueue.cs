using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Persists email messages and their outbox entries.
/// </summary>
public sealed class EmailQueue(
    IEmailRepository emailRepository,
    IEmailOutboxRepository outboxRepository,
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor,
    IEmailOutboxNotifier outboxNotifier,
    IMetricsRecorder metricsRecorder,
    ILogger<EmailQueue> logger
) : IEmailQueue
{
    public async Task EnqueueAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object?>
            {
                [LoggingProperties.Operation] = LoggingOperations.QueueEmail,
                [LoggingProperties.EmailId] = message.Id,
                [LoggingProperties.CorrelationId] = message.CorrelationId,
                [LoggingProperties.CampaignId] = message.CampaignId,
                [LoggingProperties.EmailTemplateType] = message.TemplateType,
                [LoggingProperties.RequestId] = httpContextAccessor.HttpContext?.TraceIdentifier,
            }
        );

        logger.LogInformation("{EventName} | Queue request received.", EmailLogEvents.Queue.QueueRequested);

        logger.LogInformation("{EventName} | Persisting email.", EmailLogEvents.Queue.PersistingEmail);

        var strategy = dbContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var campaignRecipient = await GetCampaignRecipientAsync(message, cancellationToken);

                var existingEmail = await emailRepository.GetByIdAsync(message.Id, cancellationToken);

                if (existingEmail is not null)
                {
                    if (existingEmail.CampaignId != message.CampaignId)
                    {
                        throw new InvalidOperationException(
                            $"Email {message.Id} already exists but belongs to a different campaign."
                        );
                    }

                    if (message.CampaignRecipientId.HasValue && campaignRecipient?.EmailMessageId != message.Id)
                    {
                        throw new InvalidOperationException(
                            $"Email {message.Id} already exists but is not associated with campaign recipient {message.CampaignRecipientId}."
                        );
                    }

                    logger.LogInformation(
                        "{EventName} | Email already exists. Skipping duplicate enqueue.",
                        EmailLogEvents.Queue.EmailPersisted
                    );

                    await transaction.CommitAsync(cancellationToken);

                    return;
                }

                // Assign ids if an id is not provided or provided ids are an empty guid
                var emailId = message.Id == Guid.Empty ? Guid.NewGuid() : message.Id;
                var correlationId = message.CorrelationId == Guid.Empty ? Guid.NewGuid() : message.CorrelationId;

                // Ensure message id/correlation id gets assigned because it's referenced throughout the queue workflow including message serialization
                message.Id = emailId;
                message.CorrelationId = correlationId;

                var emailEntity = new EmailMessageEntity(message.Id)
                {
                    CorrelationId = message.CorrelationId,
                    CampaignId = message.CampaignId,
                    Recipient = message.RecipientEmail.Address,
                    RecipientName = message.RecipientEmail.DisplayName,
                    Sender = message.SenderEmail.Address,
                    SenderName = message.SenderEmail.DisplayName,
                    Subject = message.Subject,
                    TemplateType = message.TemplateType,
                    TemplatePath = message.TemplatePath,
                    Status = EmailStatus.Pending,
                    RetryCount = 0,
                };

                await emailRepository.AddAsync(emailEntity, cancellationToken);

                var outbox = new EmailOutboxEntity
                {
                    EmailMessageId = message.Id,
                    PayloadJson = JsonSerializer.Serialize(message),
                    CreatedUtc = DateTime.UtcNow,
                };

                await outboxRepository.AddAsync(outbox, cancellationToken);

                if (campaignRecipient is not null)
                {
                    campaignRecipient.EmailMessageId = message.Id;
                    campaignRecipient.Status = EmailCampaignRecipientStatus.Queued;
                    campaignRecipient.QueuedUtc = DateTime.UtcNow;
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                // Record the email as successfully queued in the database outbox.
                metricsRecorder.EmailQueued();

                logger.LogInformation("{EventName} | Email persisted in outbox.", EmailLogEvents.Queue.EmailPersisted);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "{EventName} | Failed to persist email in outbox.",
                    EmailLogEvents.Queue.PersistenceFailed
                );

                await transaction.RollbackAsync(CancellationToken.None);

                throw;
            }
        });

        try
        {
            await outboxNotifier.NotifyAsync(message.Id, cancellationToken);
        }
        catch (OperationCanceledException ex)
        {
            logger.LogDebug(ex, "Outbox notification cancelled for email {EmailId}.", message.Id);

            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to notify outbox worker for email {EmailId}. The email remains persisted and will be picked up by scheduled reconciliation.",
                message.Id
            );
        }
    }

    private async Task<EmailCampaignRecipientEntity?> GetCampaignRecipientAsync(
        EmailMessage message,
        CancellationToken cancellationToken
    )
    {
        if (message.CampaignRecipientId is null)
            return null;

        var recipient = await dbContext.EmailCampaignRecipients.SingleOrDefaultAsync(
            x => x.Id == message.CampaignRecipientId.Value,
            cancellationToken
        );

        switch (recipient)
        {
            case null:
                throw new InvalidOperationException($"Campaign recipient {message.CampaignRecipientId} was not found.");

            case { CampaignId: var campaignId } when campaignId != message.CampaignId:
                throw new InvalidOperationException(
                    $"Campaign recipient {recipient.Id} does not belong to campaign {message.CampaignId}."
                );

            case { EmailMessageId: var emailId } when emailId.HasValue && emailId != message.Id:
                throw new InvalidOperationException(
                    $"Campaign recipient {recipient.Id} is already associated with another email."
                );

            case { Status: EmailCampaignRecipientStatus.Pending }:
                break;

            case { Status: EmailCampaignRecipientStatus.Queued, EmailMessageId: var emailId }
                when emailId == message.Id:

                break;

            default:
                throw new InvalidOperationException(
                    $"Campaign recipient {recipient.Id} cannot be queued from status {recipient.Status}."
                );
        }

        return recipient;
    }
}
