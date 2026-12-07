
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;
using Portfolio.Infra.Identity;
using Portfolio.Infra.Repository.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailConsentRepositoryTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task GetPreferenceAsync_ShouldReturnExistingPreference()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailConsentRepository(dbContext);
        var user = await AddUserAsync(dbContext, cancellationToken);

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id,
            MarketingOptIn = true,
            OptedInUtc = DateTime.UtcNow
        };

        await repository.AddPreferenceAsync(preference, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        // Act
        var result = await repository.GetPreferenceAsync(
            user.Id,
            cancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.MarketingOptIn.Should().BeTrue();
    }

    [Fact]
    public async Task GetCategoryPreferenceAsync_ShouldReturnExistingCategoryPreference()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailConsentRepository(dbContext);
        var user = await AddUserAsync(dbContext, cancellationToken);

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id
        };

        var categoryPreference = new UserEmailCategoryPreferenceEntity
        {
            UserId = user.Id,
            Category = EmailMarketingCategory.ProductUpdates,
            IsOptedIn = true,
            OptedInUtc = DateTime.UtcNow
        };

        await repository.AddPreferenceAsync(preference, cancellationToken);

        await repository.AddCategoryPreferenceAsync(
            categoryPreference,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);

        // Act
        var result = await repository.GetCategoryPreferenceAsync(
            user.Id,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.Category.Should().Be(EmailMarketingCategory.ProductUpdates);
        result.IsOptedIn.Should().BeTrue();
    }

    [Fact]
    public async Task AddHistoryAsync_ShouldPersistMasterConsentHistory()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailConsentRepository(dbContext);
        var user = await AddUserAsync(dbContext, cancellationToken);

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id,
            MarketingOptIn = true
        };

        var history = new EmailConsentHistoryEntity
        {
            UserId = user.Id,
            Action = EmailConsentAction.OptIn,
            CreatedUtc = DateTime.UtcNow,
            Source = "AccountSettings",
            ConsentVersion = "v1"
        };

        await repository.AddPreferenceAsync(preference, cancellationToken);
        await repository.AddHistoryAsync(history, cancellationToken);

        // Act
        await repository.SaveChangesAsync(cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var result = await verificationContext.EmailConsentHistory
            .AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id, cancellationToken);

        result.UserId.Should().Be(user.Id);
        result.Action.Should().Be(EmailConsentAction.OptIn);
        result.Category.Should().BeNull();
        result.Source.Should().Be("AccountSettings");
        result.ConsentVersion.Should().Be("v1");
    }

    [Fact]
    public async Task AddHistoryAsync_ShouldPersistCategoryConsentHistory()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailConsentRepository(dbContext);
        var user = await AddUserAsync(dbContext, cancellationToken);

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id
        };

        var history = new EmailConsentHistoryEntity
        {
            UserId = user.Id,
            Action = EmailConsentAction.Unsubscribe,
            CreatedUtc = DateTime.UtcNow,
            Source = "AccountSettings",
            ConsentVersion = "v1",
            Category = EmailMarketingCategory.ProductUpdates
        };

        await repository.AddPreferenceAsync(preference, cancellationToken);
        await repository.AddHistoryAsync(history, cancellationToken);

        // Act
        await repository.SaveChangesAsync(cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var result = await verificationContext.EmailConsentHistory
            .AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id, cancellationToken);

        result.UserId.Should().Be(user.Id);
        result.Action.Should().Be(EmailConsentAction.Unsubscribe);
        result.Category.Should().Be(EmailMarketingCategory.ProductUpdates);
    }

    [Fact]
    public async Task GetCategoryPreferenceAsync_ShouldSupportMultipleCategoriesForSameUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailConsentRepository(dbContext);
        var user = await AddUserAsync(dbContext, cancellationToken);

        var preference = new UserEmailPreferenceEntity
        {
            UserId = user.Id
        };

        var productUpdates = new UserEmailCategoryPreferenceEntity
        {
            UserId = user.Id,
            Category = EmailMarketingCategory.ProductUpdates,
            IsOptedIn = true
        };

        var promotions = new UserEmailCategoryPreferenceEntity
        {
            UserId = user.Id,
            Category = EmailMarketingCategory.Promotions,
            IsOptedIn = false
        };

        await repository.AddPreferenceAsync(preference, cancellationToken);

        await repository.AddCategoryPreferenceAsync(
            productUpdates,
            cancellationToken);

        await repository.AddCategoryPreferenceAsync(
            promotions,
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);

        // Act
        var productResult = await repository.GetCategoryPreferenceAsync(
            user.Id,
            EmailMarketingCategory.ProductUpdates,
            cancellationToken);

        var promotionsResult = await repository.GetCategoryPreferenceAsync(
            user.Id,
            EmailMarketingCategory.Promotions,
            cancellationToken);

        // Assert
        productResult.Should().NotBeNull();
        productResult!.IsOptedIn.Should().BeTrue();

        promotionsResult.Should().NotBeNull();
        promotionsResult!.IsOptedIn.Should().BeFalse();
    }

    private static async Task<ApplicationUser> AddUserAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = Guid.NewGuid().ToString();
        var email = $"consent-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            Id = userId,
            FirstName = "Integration",
            LastName = "Test",
            FullName = "Integration Test",
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant()
        };

        await dbContext.Users.AddAsync(user, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user;
    }
}
