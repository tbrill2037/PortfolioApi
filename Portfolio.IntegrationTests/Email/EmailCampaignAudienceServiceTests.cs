
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;
using Portfolio.Infra.Identity;
using Portfolio.Infra.Repository.Email;
using Portfolio.Infra.Services.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailCampaignAudienceServiceTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task BuildAudienceAsync_WhenEligibleUsersExist_CreatesPendingRecipients()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);
        var campaign = await AddCampaignAsync(dbContext, cancellationToken);

        var firstUser = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"first-{Guid.NewGuid():N}@example.com");

        var secondUser = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"second-{Guid.NewGuid():N}@example.com");

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(2);

        var recipients = await dbContext.EmailCampaignRecipients
            .AsNoTracking()
            .Where(x => x.CampaignId == campaign.Id)
            .ToListAsync(cancellationToken);

        recipients.Should().HaveCount(2);

        recipients.Should().OnlyContain(
            x => x.Status == EmailCampaignRecipientStatus.Pending);

        recipients.Should().OnlyContain(x => x.EmailMessageId == null);
        recipients.Should().OnlyContain(x => x.CreatedUtc != default);

        recipients.Should().ContainSingle(
            x => x.UserId == firstUser.Id
                && x.EmailAddress == firstUser.Email
                && x.RecipientName == firstUser.FullName);

        recipients.Should().ContainSingle(
            x => x.UserId == secondUser.Id
                && x.EmailAddress == secondUser.Email
                && x.RecipientName == secondUser.FullName);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenUsersAreIneligible_ExcludesThem()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);
        var campaign = await AddCampaignAsync(dbContext, cancellationToken);

        var eligibleUser = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"eligible-{Guid.NewGuid():N}@example.com");

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"master-opted-out-{Guid.NewGuid():N}@example.com",
            masterOptIn: false);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"category-opted-out-{Guid.NewGuid():N}@example.com",
            categoryOptIn: false);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"unconfirmed-{Guid.NewGuid():N}@example.com",
            emailConfirmed: false);

        var hardBounceUser = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"hard-bounce-{Guid.NewGuid():N}@example.com");

        await AddSuppressionAsync(
            dbContext,
            hardBounceUser.Email!,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        var complaintUser = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"complaint-{Guid.NewGuid():N}@example.com");

        await AddSuppressionAsync(
            dbContext,
            complaintUser.Email!,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(1);

        var recipients = await dbContext.EmailCampaignRecipients
            .AsNoTracking()
            .Where(x => x.CampaignId == campaign.Id)
            .ToListAsync(cancellationToken);

        recipients.Should().ContainSingle();

        recipients[0].UserId.Should().Be(eligibleUser.Id);
        recipients[0].EmailAddress.Should().Be(eligibleUser.Email);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenRecipientAlreadyExists_DoesNotAddDuplicate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);
        var campaign = await AddCampaignAsync(dbContext, cancellationToken);

        var user = await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"existing-{Guid.NewGuid():N}@example.com");

        await dbContext.EmailCampaignRecipients.AddAsync(
            new EmailCampaignRecipientEntity
            {
                Id = Guid.NewGuid(),
                CampaignId = campaign.Id,
                UserId = user.Id,
                EmailAddress = user.Email!,
                RecipientName = user.FullName,
                Status = EmailCampaignRecipientStatus.Pending,
                CreatedUtc = DateTime.UtcNow
            },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(0);

        var recipientCount = await dbContext.EmailCampaignRecipients
            .CountAsync(
                x => x.CampaignId == campaign.Id,
                cancellationToken);

        recipientCount.Should().Be(1);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenCalledMoreThanOnce_DoesNotDuplicateRecipients()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);
        var campaign = await AddCampaignAsync(dbContext, cancellationToken);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"repeat-{Guid.NewGuid():N}@example.com");

        // Act
        var firstResult = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        var secondResult = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        firstResult.Should().Be(1);
        secondResult.Should().Be(0);

        var recipientCount = await dbContext.EmailCampaignRecipients
            .CountAsync(
                x => x.CampaignId == campaign.Id,
                cancellationToken);

        recipientCount.Should().Be(1);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenCampaignDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var service = CreateService(dbContext);

        // Act
        var act = () => service.BuildAudienceAsync(
            Guid.NewGuid(),
            cancellationToken);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Theory]
    [InlineData(EmailCampaignStatus.Processing)]
    [InlineData(EmailCampaignStatus.Completed)]
    [InlineData(EmailCampaignStatus.Cancelled)]
    [InlineData(EmailCampaignStatus.Failed)]
    public async Task BuildAudienceAsync_WhenCampaignStatusDoesNotAllowAudienceBuilding_ThrowsInvalidOperationException(
        EmailCampaignStatus status)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        var campaign = await AddCampaignAsync(
            dbContext,
            cancellationToken,
            status: status);

        // Act
        var act = () => service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenCampaignCategoryIsInvalid_ThrowsInvalidOperationException()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        var campaign = await AddCampaignAsync(
            dbContext,
            cancellationToken,
            category: (EmailMarketingCategory)999);

        // Act
        var act = () => service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenNoEligibleUsersExist_ReturnsZero()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);
        var campaign = await AddCampaignAsync(dbContext, cancellationToken);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"opted-out-{Guid.NewGuid():N}@example.com",
            masterOptIn: false);

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(0);

        var recipientCount = await dbContext.EmailCampaignRecipients
            .CountAsync(
                x => x.CampaignId == campaign.Id,
                cancellationToken);

        recipientCount.Should().Be(0);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenUserOnlyOptsIntoDifferentCategory_ExcludesUser()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        var campaign = await AddCampaignAsync(
            dbContext,
            cancellationToken,
            category: EmailMarketingCategory.ProductUpdates);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"different-category-{Guid.NewGuid():N}@example.com",
            category: EmailMarketingCategory.Promotions);

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task BuildAudienceAsync_WhenCampaignIsScheduled_BuildsAudience()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();
        await CleanDatabaseAsync(dbContext, cancellationToken);

        var service = CreateService(dbContext);

        var campaign = await AddCampaignAsync(
            dbContext,
            cancellationToken,
            status: EmailCampaignStatus.Scheduled);

        await AddUserWithConsentAsync(
            dbContext,
            cancellationToken,
            $"scheduled-{Guid.NewGuid():N}@example.com");

        // Act
        var result = await service.BuildAudienceAsync(
            campaign.Id,
            cancellationToken);

        // Assert
        result.Should().Be(1);
    }

    private static EmailCampaignAudienceService CreateService(
        ApplicationDbContext dbContext)
    {
        var consentRepository = new EmailConsentRepository(dbContext);
        var suppressionRepository = new EmailSuppressionRepository(dbContext);

        var eligibilityRepository =
            new EmailMarketingEligibilityRepository(dbContext);

        var eligibilityService = new EmailMarketingEligibilityService(
            consentRepository,
            suppressionRepository,
            eligibilityRepository);

        return new EmailCampaignAudienceService(
            dbContext,
            eligibilityService);
    }

    private static async Task CleanDatabaseAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.EmailCampaignRecipients
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.EmailCampaigns
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.EmailSuppressions
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.UserEmailCategoryPreferences
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.EmailConsentHistory
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.UserEmailPreferences
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.Users
            .Where(x => x.Email != null
                && x.Email.EndsWith("@example.com"))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static async Task<EmailCampaignEntity> AddCampaignAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken,
        EmailCampaignStatus status = EmailCampaignStatus.Draft,
        EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates)
    {
        var campaign = new EmailCampaignEntity
        {
            Id = Guid.NewGuid(),
            Name = $"Integration Test Campaign {Guid.NewGuid():N}",
            Status = status,
            TemplateKey = "TestTemplate",
            Category = category,
            CreatedUtc = DateTime.UtcNow
        };

        await dbContext.EmailCampaigns.AddAsync(
            campaign,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return campaign;
    }

    private static async Task<ApplicationUser> AddUserWithConsentAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken,
        string email,
        bool masterOptIn = true,
        bool categoryOptIn = true,
        bool emailConfirmed = true,
        EmailMarketingCategory category = EmailMarketingCategory.ProductUpdates)
    {
        var userId = Guid.NewGuid().ToString();

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = email,
            Email = email,
            EmailConfirmed = emailConfirmed,
            FirstName = "Integration",
            LastName = "Test",
            FullName = "Integration Test"
        };

        var preference = new UserEmailPreferenceEntity
        {
            UserId = userId,
            MarketingOptIn = masterOptIn,
            OptedInUtc = masterOptIn ? DateTime.UtcNow : null,
            UnsubscribedUtc = masterOptIn ? null : DateTime.UtcNow
        };

        var categoryPreference = new UserEmailCategoryPreferenceEntity
        {
            UserId = userId,
            Category = category,
            IsOptedIn = categoryOptIn,
            OptedInUtc = categoryOptIn ? DateTime.UtcNow : null,
            UnsubscribedUtc = categoryOptIn ? null : DateTime.UtcNow
        };

        await dbContext.Users.AddAsync(user, cancellationToken);

        await dbContext.UserEmailPreferences.AddAsync(
            preference,
            cancellationToken);

        await dbContext.UserEmailCategoryPreferences.AddAsync(
            categoryPreference,
            cancellationToken);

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
            CreatedUtc = DateTime.UtcNow
        };

        await dbContext.EmailSuppressions.AddAsync(
            suppression,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
