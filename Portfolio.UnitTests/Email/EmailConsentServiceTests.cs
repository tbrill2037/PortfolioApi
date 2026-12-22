using FluentAssertions;
using Moq;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Services.Email;
using Xunit;

namespace Portfolio.UnitTests.Email;

public sealed class EmailConsentServiceTests
{
    private readonly Mock<IEmailConsentRepository> _repository = new();
    private readonly EmailConsentService _service;

    public EmailConsentServiceTests()
    {
        _service = new EmailConsentService(_repository.Object);
    }

    [Fact]
    public async Task SetMasterConsentAsync_WhenOptingIn_CreatesPreferenceAndHistory()
    {
        const string userId = "user-1";

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailPreferenceEntity?)null);

        await _service.SetMasterConsentAsync(userId, true, "AccountSettings", "v1", null, CancellationToken.None);

        _repository.Verify(
            x =>
                x.AddPreferenceAsync(
                    It.Is<UserEmailPreferenceEntity>(p => p.UserId == userId && p.MarketingOptIn),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(
            x =>
                x.AddHistoryAsync(
                    It.Is<EmailConsentHistoryEntity>(h =>
                        h.UserId == userId
                        && h.Action == EmailConsentAction.OptIn
                        && h.Category == null
                        && h.Source == "AccountSettings"
                        && h.ConsentVersion == "v1"
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetMasterConsentAsync_WhenFirstChoiceIsOptOut_CreatesHistory()
    {
        const string userId = "user-1";

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailPreferenceEntity?)null);

        await _service.SetMasterConsentAsync(userId, false, "UnsubscribeLink", "v1", null, CancellationToken.None);

        _repository.Verify(
            x =>
                x.AddHistoryAsync(
                    It.Is<EmailConsentHistoryEntity>(h =>
                        h.Action == EmailConsentAction.Unsubscribe && h.Category == null
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetMasterConsentAsync_WhenConsentIsUnchanged_DoesNotSave()
    {
        const string userId = "user-1";

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity { UserId = userId, MarketingOptIn = true });

        await _service.SetMasterConsentAsync(userId, true, "AccountSettings", "v1", null, CancellationToken.None);

        _repository.Verify(
            x => x.AddHistoryAsync(It.IsAny<EmailConsentHistoryEntity>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetMasterConsentAsync_WhenOptingOut_PreservesCategoryPreferences()
    {
        const string userId = "user-1";

        var preference = new UserEmailPreferenceEntity { UserId = userId, MarketingOptIn = true };

        _repository.Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(preference);

        await _service.SetMasterConsentAsync(userId, false, "AccountSettings", "v1", null, CancellationToken.None);

        preference.MarketingOptIn.Should().BeFalse();

        _repository.Verify(
            x =>
                x.AddCategoryPreferenceAsync(
                    It.IsAny<UserEmailCategoryPreferenceEntity>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task SetCategoryConsentAsync_WhenOptingIn_CreatesCategoryPreferenceAndHistory()
    {
        const string userId = "user-1";
        const EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates;

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity { UserId = userId });

        _repository
            .Setup(x => x.GetCategoryPreferenceAsync(userId, category, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailCategoryPreferenceEntity?)null);

        await _service.SetCategoryConsentAsync(
            userId,
            category,
            true,
            "AccountSettings",
            "v1",
            null,
            CancellationToken.None
        );

        _repository.Verify(
            x =>
                x.AddCategoryPreferenceAsync(
                    It.Is<UserEmailCategoryPreferenceEntity>(p =>
                        p.UserId == userId && p.Category == category && p.IsOptedIn
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(
            x =>
                x.AddHistoryAsync(
                    It.Is<EmailConsentHistoryEntity>(h =>
                        h.UserId == userId && h.Action == EmailConsentAction.OptIn && h.Category == category
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetCategoryConsentAsync_WhenFirstChoiceIsOptOut_CreatesHistory()
    {
        const string userId = "user-1";
        const EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates;

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity { UserId = userId });

        _repository
            .Setup(x => x.GetCategoryPreferenceAsync(userId, category, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailCategoryPreferenceEntity?)null);

        await _service.SetCategoryConsentAsync(
            userId,
            category,
            false,
            "AccountSettings",
            "v1",
            null,
            CancellationToken.None
        );

        _repository.Verify(
            x =>
                x.AddHistoryAsync(
                    It.Is<EmailConsentHistoryEntity>(h =>
                        h.Action == EmailConsentAction.Unsubscribe && h.Category == category
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetCategoryConsentAsync_WhenConsentIsUnchanged_DoesNotSave()
    {
        const string userId = "user-1";
        const EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates;

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity { UserId = userId });

        _repository
            .Setup(x => x.GetCategoryPreferenceAsync(userId, category, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new UserEmailCategoryPreferenceEntity
                {
                    UserId = userId,
                    Category = category,
                    IsOptedIn = true,
                }
            );

        await _service.SetCategoryConsentAsync(
            userId,
            category,
            true,
            "AccountSettings",
            "v1",
            null,
            CancellationToken.None
        );

        _repository.Verify(
            x => x.AddHistoryAsync(It.IsAny<EmailConsentHistoryEntity>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetCategoryConsentAsync_WhenChangingOneCategory_DoesNotModifyAnother()
    {
        const string userId = "user-1";
        const EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates;

        var existingCategory = new UserEmailCategoryPreferenceEntity
        {
            UserId = userId,
            Category = category,
            IsOptedIn = false,
        };

        _repository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity { UserId = userId });

        _repository
            .Setup(x => x.GetCategoryPreferenceAsync(userId, category, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCategory);

        await _service.SetCategoryConsentAsync(
            userId,
            category,
            true,
            "AccountSettings",
            "v1",
            null,
            CancellationToken.None
        );

        existingCategory.IsOptedIn.Should().BeTrue();

        _repository.Verify(
            x => x.AddPreferenceAsync(It.IsAny<UserEmailPreferenceEntity>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
