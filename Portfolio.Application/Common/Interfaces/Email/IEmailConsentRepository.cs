using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailConsentRepository
{
    Task<UserEmailPreferenceEntity?> GetPreferenceAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<UserEmailCategoryPreferenceEntity?> GetCategoryPreferenceAsync(
        string userId,
        EmailMarketingCategory category,
        CancellationToken cancellationToken);

    Task AddPreferenceAsync(
        UserEmailPreferenceEntity preference,
        CancellationToken cancellationToken);

    Task AddCategoryPreferenceAsync(
        UserEmailCategoryPreferenceEntity preference,
        CancellationToken cancellationToken);

    Task AddHistoryAsync(
        EmailConsentHistoryEntity history,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}