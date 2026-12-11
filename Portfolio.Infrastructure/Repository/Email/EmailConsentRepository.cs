using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;

namespace Portfolio.Infra.Repository.Email;

/// <summary>
/// Persists user email consent preferences and consent history.
/// </summary>
public sealed class EmailConsentRepository(ApplicationDbContext dbContext) : IEmailConsentRepository
{
    public Task<UserEmailPreferenceEntity?> GetPreferenceAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return dbContext.UserEmailPreferences
            .FirstOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);
    }

    public Task<UserEmailCategoryPreferenceEntity?> GetCategoryPreferenceAsync(
        string userId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken)
    {
        return dbContext.UserEmailCategoryPreferences
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.Category == category,
                cancellationToken);
    }

    public async Task AddPreferenceAsync(
        UserEmailPreferenceEntity preference,
        CancellationToken cancellationToken)
    {
        await dbContext.UserEmailPreferences.AddAsync(
            preference,
            cancellationToken);
    }

    public async Task AddCategoryPreferenceAsync(
        UserEmailCategoryPreferenceEntity preference,
        CancellationToken cancellationToken)
    {
        await dbContext.UserEmailCategoryPreferences.AddAsync(
            preference,
            cancellationToken);
    }

    public async Task AddHistoryAsync(
        EmailConsentHistoryEntity history,
        CancellationToken cancellationToken)
    {
        await dbContext.EmailConsentHistory.AddAsync(
            history,
            cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}