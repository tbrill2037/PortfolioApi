using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Provides persistence operations for email suppression records.
/// </summary>
public sealed class EmailSuppressionRepository : IEmailSuppressionRepository
{
    private readonly ApplicationDbContext _dbContext;

    public EmailSuppressionRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(
        string normalizedEmailAddress,
        EmailSuppressionReason reason,
        CancellationToken cancellationToken)
    {
        return _dbContext.EmailSuppressions.AnyAsync(
            x => x.NormalizedEmailAddress == normalizedEmailAddress
                && x.Reason == reason,
            cancellationToken);
    }

    public async Task AddAsync(
        EmailSuppressionEntity suppression,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(suppression);

        await _dbContext.EmailSuppressions.AddAsync(
            suppression,
            cancellationToken);
    }
}