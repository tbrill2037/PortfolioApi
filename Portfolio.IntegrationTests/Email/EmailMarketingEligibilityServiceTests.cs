
using FluentAssertions;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;
using Portfolio.Infra.Identity;
using Portfolio.Infra.Repository.Email;
using Portfolio.Infra.Services.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailMarketingEligibilityServiceTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task IsEligibleAsync_WhenConsentIsValidAndNoSuppressionExists_ReturnsTrue()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenMasterConsentIsDisabled_ReturnsFalse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            masterOptIn: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenCategoryConsentIsDisabled_ReturnsFalse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            categoryOptIn: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenHardBounceSuppressionExists_ReturnsFalse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        await AddSuppressionAsync(
            dbContext,
            user.Email!,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenComplaintSuppressionExists_ReturnsFalse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        await AddSuppressionAsync(
            dbContext,
            user.Email!,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEligibleAsync_WhenCategoryPreferenceIsMissing_ReturnsFalse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            addCategoryPreference: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.IsEligibleAsync(
            user.Id,
            user.Email!,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenConsentIsValid_ReturnsUserId()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().Contain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenMasterConsentIsDisabled_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            masterOptIn: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenCategoryConsentIsDisabled_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            categoryOptIn: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenCategoryPreferenceIsMissing_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            addCategoryPreference: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenHardBounceSuppressionExists_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        await AddSuppressionAsync(
            dbContext,
            user.Email!,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenComplaintSuppressionExists_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(dbContext, cancellationToken);

        await AddSuppressionAsync(
            dbContext,
            user.Email!,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenEmailIsNotConfirmed_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            emailConfirmed: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotContain(user.Id);
    }

    [Fact]
    public async Task GetEligibleUserIdsAsync_WhenEmailIsMissing_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            includeEmail: false);

        var service = CreateService(dbContext);

        // Act
        var result = await service.GetEligibleUserIdsAsync(
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        user.Email.Should().BeNull();
        result.Should().NotContain(user.Id);
    }

    private static EmailMarketingEligibilityService CreateService(
        ApplicationDbContext dbContext)
    {
        var consentRepository = new EmailConsentRepository(dbContext);
        var suppressionRepository = new EmailSuppressionRepository(dbContext);
        var eligibilityRepository = new EmailMarketingEligibilityRepository(dbContext);

        return new EmailMarketingEligibilityService(
            consentRepository,
            suppressionRepository,
            eligibilityRepository);
    }

    private static async Task<ApplicationUser> AddUserWithConsentAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken,
        bool masterOptIn = true,
        bool categoryOptIn = true,
        bool addCategoryPreference = true,
        bool emailConfirmed = true,
        bool includeEmail = true)
    {
        var userId = Guid.NewGuid().ToString();
        var userName = $"eligibility-{Guid.NewGuid():N}";
        var email = includeEmail
            ? $"eligibility-{Guid.NewGuid():N}@example.com"
            : null;

        var user = new ApplicationUser
        {
            Id = userId,
            FirstName = "John",
            LastName = "Doe",
            FullName = "John Doe",
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email?.ToUpperInvariant(),
            EmailConfirmed = emailConfirmed
        };

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id,
            MarketingOptIn = masterOptIn
        };

        await dbContext.Users.AddAsync(user, cancellationToken);
        await dbContext.UserEmailPreferences.AddAsync(
            preference,
            cancellationToken);

        if (addCategoryPreference)
        {
            var categoryPreference = new UserEmailCategoryPreferenceEntity
            {
                UserId = user.Id,
                Category = EmailMarketingCategory.ProductUpdates,
                IsOptedIn = categoryOptIn
            };

            await dbContext.UserEmailCategoryPreferences.AddAsync(
                categoryPreference,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return user;
    }

    private static async Task AddSuppressionAsync(
        ApplicationDbContext dbContext,
        string email,
        EmailSuppressionReason reason,
        CancellationToken cancellationToken)
    {
        var suppression = new EmailSuppressionEntity
        {
            Id = Guid.NewGuid(),
            NormalizedEmailAddress = email.Trim().ToUpperInvariant(),
            Reason = reason,
            CreatedUtc = DateTime.UtcNow,
            ProviderMessageId = $"provider-message-{Guid.NewGuid():N}"
        };

        await dbContext.EmailSuppressions.AddAsync(
            suppression,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
