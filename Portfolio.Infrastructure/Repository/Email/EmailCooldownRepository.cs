using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Provides persistence operations for email cooldown tracking.
/// </summary>
public sealed class EmailCooldownRepository(ApplicationDbContext dbContext) : IEmailCooldownRepository
{
    public Task<EmailRequestEntity?> GetLastRequestAsync(
        EmailCooldownContext cooldownContext,
        CancellationToken cancellationToken
    )
    {
        return dbContext
            .EmailRequests.Where(x =>
                x.EmailAddress == cooldownContext.EmailAddress && x.EmailType == cooldownContext.EmailType.ToString()
            )
            .OrderByDescending(x => x.RequestedUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(EmailRequestEntity request, CancellationToken cancellationToken)
    {
        await dbContext.EmailRequests.AddAsync(request, cancellationToken);
    }
}
