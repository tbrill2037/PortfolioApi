using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Provides persistence operations for email delivery events.
/// </summary>
public sealed class EmailEventRepository(ApplicationDbContext dbContext) : IEmailEventRepository
{
    public async Task AddAsync(
        EmailMessageEntity email,
        EmailEvent emailEvent,
        EmailEventType eventType,
        CancellationToken cancellationToken)
    {
        var entity = new EmailEventEntity
        {
            EmailMessageId = email.Id,
            ProviderMessageId = emailEvent.ProviderMessageId,
            TransportMessageId = emailEvent.TransportMessageId,
            TransportTopic = emailEvent.TransportTopic,
            EventType = eventType,
            PayloadJson = emailEvent.RawPayload,
            ReceivedUtc = emailEvent.ReceivedUtc,
            CreatedUtc = DateTime.UtcNow
        };

        await dbContext.EmailEvents.AddAsync(entity, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        string transportMessageId,
        CancellationToken cancellationToken)
    {
        return dbContext.EmailEvents.AnyAsync(
            x => x.TransportMessageId == transportMessageId,
            cancellationToken);
    }
}