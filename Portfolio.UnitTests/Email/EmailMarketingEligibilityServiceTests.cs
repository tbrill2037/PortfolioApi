
using FluentAssertions;
using Moq;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Services.Email;
using Xunit;

namespace Portfolio.UnitTests.Email;

public sealed class EmailMarketingEligibilityServiceTests
{
    private readonly Mock<IEmailConsentRepository> _consentRepository = new();
    private readonly Mock<IEmailSuppressionRepository> _suppressionRepository = new();
    private readonly Mock<IEmailMarketingEligibilityRepository> _eligibilityRepository = new();
    private readonly EmailMarketingEligibilityService _service;

    public EmailMarketingEligibilityServiceTests()
    {
        _service = new EmailMarketingEligibilityService(
            _consentRepository.Object,
            _suppressionRepository.Object,
            _eligibilityRepository.Object);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenMasterConsentIsMissing_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        _consentRepository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailPreferenceEntity?)null);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();

        _consentRepository.Verify(
            x => x.GetCategoryPreferenceAsync(
                It.IsAny<string>(),
                It.IsAny<EmailMarketingCategory>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenMasterConsentIsDisabled_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        _consentRepository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity
            {
                UserId = userId,
                MarketingOptIn = false
            });

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();

        _consentRepository.Verify(
            x => x.GetCategoryPreferenceAsync(
                It.IsAny<string>(),
                It.IsAny<EmailMarketingCategory>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenCategoryPreferenceIsMissing_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        SetupMasterConsent(userId, true);

        _consentRepository
            .Setup(x => x.GetCategoryPreferenceAsync(
                userId,
                EmailMarketingCategory.ProductUpdates,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEmailCategoryPreferenceEntity?)null);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenCategoryConsentIsDisabled_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        SetupMasterConsent(userId, true);
        SetupCategoryConsent(userId, false);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenHardBounceSuppressionExists_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        SetupValidConsent(userId);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                "JOHN@EXAMPLE.COM",
                EmailSuppressionReason.HardBounce,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            " john@example.com ",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                "JOHN@EXAMPLE.COM",
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IsEligibleAsync_WhenComplaintSuppressionExists_ReturnsFalse()
    {
        // Arrange
        const string userId = "user-1";

        SetupValidConsent(userId);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                "JOHN@EXAMPLE.COM",
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenConsentIsValidAndNoSuppressionExists_ReturnsTrue()
    {
        // Arrange
        const string userId = "user-1";

        SetupValidConsent(userId);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.IsEligibleAsync(
            userId,
            "john@example.com",
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeTrue();

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                "JOHN@EXAMPLE.COM",
                EmailSuppressionReason.HardBounce,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                "JOHN@EXAMPLE.COM",
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenRepositoryReturnsEligibleUsers_ReturnsUserIds()
    {
        // Arrange
        var expectedUserIds = new HashSet<string>
        {
            "user-1",
            "user-2"
        };

        _eligibilityRepository
            .Setup(x => x.GetEligibleUserIdsAsync(
                EmailMarketingCategory.ProductUpdates,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUserIds);

        // Act
        var result = await _service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeEquivalentTo(expectedUserIds);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenRepositoryReturnsNoEligibleUsers_ReturnsEmptySet()
    {
        // Arrange
        _eligibilityRepository
            .Setup(x => x.GetEligibleUserIdsAsync(
                EmailMarketingCategory.ProductUpdates,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>());

        // Act
        var result = await _service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }

    private void SetupMasterConsent(string userId, bool isOptedIn)
    {
        _consentRepository
            .Setup(x => x.GetPreferenceAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailPreferenceEntity
            {
                UserId = userId,
                MarketingOptIn = isOptedIn
            });
    }

    private void SetupCategoryConsent(string userId, bool isOptedIn)
    {
        _consentRepository
            .Setup(x => x.GetCategoryPreferenceAsync(
                userId,
                EmailMarketingCategory.ProductUpdates,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserEmailCategoryPreferenceEntity
            {
                UserId = userId,
                Category = EmailMarketingCategory.ProductUpdates,
                IsOptedIn = isOptedIn
            });
    }

    private void SetupValidConsent(string userId)
    {
        SetupMasterConsent(userId, true);
        SetupCategoryConsent(userId, true);
    }
}
