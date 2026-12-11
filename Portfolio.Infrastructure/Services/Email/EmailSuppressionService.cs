using Microsoft.Extensions.Logging;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Applies marketing suppressions based on email provider events.
/// </summary>
public sealed class EmailSuppressionService(
    IEmailSuppressionRepository suppressionRepository,
    ILogger<EmailSuppressionService> logger)
    : IEmailSuppressionService
{
    public async Task ProcessAsync(
        string recipientEmail,
        EmailEvent emailEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(recipientEmail);
        ArgumentNullException.ThrowIfNull(emailEvent);

        var reason = GetSuppressionReason(emailEvent);

        if (reason is null)
        {
            return;
        }

        var normalizedEmailAddress = recipientEmail
            .Trim()
            .ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedEmailAddress))
        {
            return;
        }

        var alreadySuppressed = await suppressionRepository.ExistsAsync(
            normalizedEmailAddress,
            reason.Value,
            cancellationToken);

        if (alreadySuppressed)
        {
            logger.LogInformation(
                "{EventName} | Email address is already suppressed. Reason={SuppressionReason}, ProviderMessageId={ProviderMessageId}",
                EmailLogEvents.Suppression.AlreadySuppressed,
                reason.Value,
                emailEvent.ProviderMessageId);

            return;
        }

        var suppression = new EmailSuppressionEntity
        {
            NormalizedEmailAddress = normalizedEmailAddress,
            Reason = reason.Value,
            CreatedUtc = DateTime.UtcNow,
            ProviderMessageId = emailEvent.ProviderMessageId
        };

        await suppressionRepository.AddAsync(
            suppression,
            cancellationToken);

        logger.LogInformation(
            "{EventName} | Email address added to marketing suppression list. Reason={SuppressionReason}, ProviderMessageId={ProviderMessageId}",
            EmailLogEvents.Suppression.SuppressionCreated,
            reason.Value,
            emailEvent.ProviderMessageId);
    }

    private static EmailSuppressionReason? GetSuppressionReason(
        EmailEvent emailEvent)
    {
        return emailEvent.EventType switch
        {
            EmailEventType.Complaint =>
                EmailSuppressionReason.Complaint,

            EmailEventType.Bounce
                when emailEvent.BounceType == EmailBounceType.Permanent =>
                EmailSuppressionReason.HardBounce,

            _ => null
        };
    }
}