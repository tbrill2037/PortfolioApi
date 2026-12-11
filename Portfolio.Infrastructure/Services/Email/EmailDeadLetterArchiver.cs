using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Archives failed email messages received from the dead letter queue.
/// </summary>
public sealed class EmailDeadLetterArchiver(
    IEmailDeadLetterRepository deadLetterRepository,
    IEmailRepository emailRepository,
    ApplicationDbContext dbContext,
    ILogger<EmailDeadLetterArchiver> logger)
    : IEmailDeadLetterArchiver
{
    /// <summary>
    /// Archives a failed email message and updates its related email record.
    /// </summary>
    public async Task ArchiveAsync(
        EmailDeadLetterMessage message,
        EmailMessage? email,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            [LoggingProperties.Operation] = LoggingOperations.ProcessDeadLetter,
            [LoggingProperties.QueueMessageId] = message.QueueMessageId,
            [LoggingProperties.EmailId] = email?.Id,
        });

        var failureReason = exception?.Message
            ?? "Message moved to dead letter queue after retries were exhausted.";

        logger.LogInformation(
            "{EventName} | Archiving DLQ email message.",
            EmailLogEvents.Dlq.Received);

        var strategy = dbContext.Database.CreateExecutionStrategy();

        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

                var entity = new EmailDeadLetterEntity
                {
                    EmailMessageId = email?.Id,
                    QueueMessageId = message.QueueMessageId,
                    Payload = message.Body,
                    FailureReason = failureReason,
                    ExceptionType = exception?.GetType().FullName,
                    ReceiveCount = message.ReceiveCount,
                    CreatedUtc = DateTime.UtcNow
                };

                await deadLetterRepository.AddAsync(entity, cancellationToken);

                if (email is not null)
                {
                    var updated = await emailRepository.MarkDeadLetteredAsync(
                        email.Id,
                        failureReason,
                        cancellationToken);

                    if (!updated)
                        throw new InvalidOperationException(
                            $"Unable to mark email '{email.Id}' as dead-lettered.");
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
            && postgresException.ConstraintName == "IX_EmailDeadLetters_QueueMessageId")
        {
            logger.LogInformation("{EventName} | DLQ message was already archived.", EmailLogEvents.Dlq.AlreadyDeadLettered);

            return;
        }

        logger.LogWarning(
            "{EventName} | DLQ message archived. QueueMessageId={QueueMessageId}",
            EmailLogEvents.Dlq.DlqArchived,
            message.QueueMessageId);
    }
}