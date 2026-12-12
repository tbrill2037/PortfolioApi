using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Provides persistence operations for email dead letter records.
/// </summary>
public sealed class EmailDeadLetterRepository(ApplicationDbContext dbContext) : IEmailDeadLetterRepository
{
    public async Task AddAsync(EmailDeadLetterEntity entity, CancellationToken cancellationToken)
    {
        await dbContext.EmailDeadLetters.AddAsync(entity, cancellationToken);
    }
}
