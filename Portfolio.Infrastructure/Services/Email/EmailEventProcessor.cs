using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Domain.Services.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Processes email provider lifecycle events and updates email status records.
/// </summary>
public sealed class EmailEventProcessor : IEmailEventProcessor
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailRepository _emailRepository;
    private readonly IEmailSuppressionService _suppressionService;
    private readonly IEmailEventRepository _eventRepository;
    private readonly ILogger<EmailEventProcessor> _logger;

    public EmailEventProcessor(
        ApplicationDbContext dbContext,
        IEmailRepository emailRepository,
        IEmailSuppressionService suppressionService,
        IEmailEventRepository eventRepository,
        ILogger<EmailEventProcessor> logger)
    {
        _dbContext = dbContext;
        _emailRepository = emailRepository;
        _suppressionService = suppressionService;
        _eventRepository = eventRepository;
        _logger = logger;
    }

    /// <summary>
    /// Processes an email provider event and updates the related email lifecycle state.
    /// </summary>
    public async Task ProcessAsync(
        EmailEvent emailEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(emailEvent);

        var providerMessageId = emailEvent.ProviderMessageId;
        var eventType = emailEvent.EventType;

        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            [LoggingProperties.Operation] = LoggingOperations.ProcessEmailEvent,
            [LoggingProperties.ProviderMessageId] = providerMessageId,
            [LoggingProperties.EmailEventType] = eventType,
            [LoggingProperties.ProviderReceivedUtc] = emailEvent.ReceivedUtc
        });

        var transportMessageId = emailEvent.TransportMessageId;

        if (!string.IsNullOrWhiteSpace(transportMessageId))
        {
            var alreadyProcessed = await _eventRepository.ExistsAsync(
                transportMessageId,
                cancellationToken);

            if (alreadyProcessed)
            {
                _logger.LogInformation(
                    "{EventName} | Transport notification already processed. TransportMessageId={TransportMessageId}",
                    EmailLogEvents.Provider.EventAlreadyProcessed,
                    transportMessageId);

                return;
            }
        }

        var strategy = _dbContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var email = await _emailRepository.GetEventDetailsByProviderMessageIdAsync(
                    providerMessageId,
                    cancellationToken);

                if (email is null)
                {
                    _logger.LogWarning(
                        "{EventName} | Email record not found. Provider event ignored.",
                        EmailLogEvents.Provider.EventEmailMissing);

                    return;
                }

                using var emailScope = _logger.BeginScope(new Dictionary<string, object?>
                {
                    [LoggingProperties.EmailId] = email.Email.Id,
                    [LoggingProperties.CorrelationId] = email.Email.CorrelationId,
                    [LoggingProperties.CampaignId] = email.Email.CampaignId,
                    [LoggingProperties.CampaignRecipientId] = email.CampaignRecipientId,
                    [LoggingProperties.EmailTemplateType] = email.Email.TemplateType
                });

                await _eventRepository.AddAsync(
                    email.Email,
                    emailEvent,
                    eventType,
                    cancellationToken);

                await _suppressionService.ProcessAsync(
                    email.Email.Recipient,
                    emailEvent,
                    cancellationToken);

                var previousStatus = email.Email.Status;

                ApplyStatusTransition(email.Email, eventType);

                if (previousStatus != email.Email.Status)
                {
                    _logger.LogInformation(
                        "{EventName} | Email status updated. Previous={PreviousStatus}, Current={CurrentStatus}",
                        EmailLogEvents.Provider.StatusUpdated,
                        previousStatus,
                        email.Email.Status);
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "{EventName} | Provider event processed.",
                    EmailLogEvents.Provider.EventProcessed);
            }
            catch (DbUpdateException ex)
                when (IsDuplicateTransportMessage(ex))
            {
                _logger.LogInformation(
                    "{EventName} | Duplicate transport notification ignored. TransportMessageId={TransportMessageId}, EventType={EventType}",
                    EmailLogEvents.Provider.EventAlreadyProcessed,
                    transportMessageId,
                    eventType);
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning(
                    ex,
                    "{EventName} | Provider processing cancelled.",
                    EmailLogEvents.Provider.EventCancelled);

                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "{EventName} | Failed processing provider event.",
                    EmailLogEvents.Provider.EventFailed);

                throw;
            }
        });
    }

    private static void ApplyStatusTransition(
        EmailMessageEntity email,
        EmailEventType eventType)
    {
        if (!EmailStatusTransitionValidator.CanTransition(email.Status, eventType))
        {
            return;
        }

        email.Status = eventType switch
        {
            EmailEventType.Send => EmailStatus.Sent,
            EmailEventType.Delivery => EmailStatus.Delivered,
            EmailEventType.Bounce => EmailStatus.Bounced,
            EmailEventType.Complaint => EmailStatus.Complained,
            EmailEventType.Reject => EmailStatus.Rejected,
            EmailEventType.RenderingFailure => EmailStatus.Failed,
            EmailEventType.Open => EmailStatus.Opened,
            EmailEventType.Click => EmailStatus.Clicked,
            EmailEventType.DeliveryDelay => EmailStatus.DeliveryDelay,
            EmailEventType.Subscription => EmailStatus.Subscription,
            _ => email.Status
        };
    }

    private static bool IsDuplicateTransportMessage(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
            && postgresException.ConstraintName == "IX_EmailEvents_TransportMessageId";
    }
}