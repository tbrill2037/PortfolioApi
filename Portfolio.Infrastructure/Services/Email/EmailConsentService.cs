using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Manages master and category-level marketing consent.
/// </summary>
public sealed class EmailConsentService : IEmailConsentService
{
    private readonly IEmailConsentRepository _consentRepository;

    public EmailConsentService(IEmailConsentRepository consentRepository)
    {
        _consentRepository = consentRepository;
    }

    public async Task SetMasterConsentAsync(
        string userId,
        bool isOptedIn,
        string source,
        string consentVersion,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var preference = await _consentRepository.GetPreferenceAsync(
            userId,
            cancellationToken);

        var isNewPreference = preference is null;

        if (preference is null)
        {
            preference = new UserEmailPreferenceEntity
            {
                UserId = userId
            };

            await _consentRepository.AddPreferenceAsync(
                preference,
                cancellationToken);
        }

        if (!isNewPreference && preference.MarketingOptIn == isOptedIn)
            return;

        var now = DateTime.UtcNow;

        preference.MarketingOptIn = isOptedIn;

        if (isOptedIn)
            preference.OptedInUtc = now;
        else
            preference.UnsubscribedUtc = now;

        await _consentRepository.AddHistoryAsync(
            CreateHistory(
                userId,
                isOptedIn,
                source,
                consentVersion,
                ipAddress,
                now),
            cancellationToken);

        await _consentRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task SetCategoryConsentAsync(
        string userId,
        EmailMarketingCategory category,
        bool isOptedIn,
        string source,
        string consentVersion,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var preference = await _consentRepository.GetPreferenceAsync(
            userId,
            cancellationToken);

        if (preference is null)
        {
            preference = new UserEmailPreferenceEntity
            {
                UserId = userId
            };

            await _consentRepository.AddPreferenceAsync(
                preference,
                cancellationToken);
        }

        var categoryPreference = await _consentRepository.GetCategoryPreferenceAsync(
            userId,
            category,
            cancellationToken);

        var isNewCategoryPreference = categoryPreference is null;

        if (categoryPreference is null)
        {
            categoryPreference = new UserEmailCategoryPreferenceEntity
            {
                UserId = userId,
                Category = category
            };

            await _consentRepository.AddCategoryPreferenceAsync(
                categoryPreference,
                cancellationToken);
        }

        if (!isNewCategoryPreference && categoryPreference.IsOptedIn == isOptedIn)
            return;

        var now = DateTime.UtcNow;

        categoryPreference.IsOptedIn = isOptedIn;

        if (isOptedIn)
            categoryPreference.OptedInUtc = now;
        else
            categoryPreference.UnsubscribedUtc = now;

        await _consentRepository.AddHistoryAsync(
            CreateHistory(
                userId,
                isOptedIn,
                source,
                consentVersion,
                ipAddress,
                now,
                category),
            cancellationToken);

        await _consentRepository.SaveChangesAsync(cancellationToken);
    }

    private static EmailConsentHistoryEntity CreateHistory(
        string userId,
        bool isOptedIn,
        string source,
        string consentVersion,
        string? ipAddress,
        DateTime createdUtc,
        EmailMarketingCategory? category = null)
    {
        return new EmailConsentHistoryEntity
        {
            UserId = userId,
            Action = isOptedIn
                ? EmailConsentAction.OptIn
                : EmailConsentAction.Unsubscribe,
            CreatedUtc = createdUtc,
            Source = source,
            ConsentVersion = consentVersion,
            IpAddress = ipAddress,
            Category = category
        };
    }
}
