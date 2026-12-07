
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Repository.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailSuppressionRepositoryTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task ExistsAsync_ShouldMatchNormalizedAddressAndReason()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var email = $"suppression-{Guid.NewGuid():N}@example.com";
        var normalizedEmail = email.Trim().ToUpperInvariant();

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailSuppressionRepository(dbContext);

        var suppression = new EmailSuppressionEntity
        {
            Id = Guid.NewGuid(),
            NormalizedEmailAddress = normalizedEmail,
            Reason = EmailSuppressionReason.HardBounce,
            CreatedUtc = DateTime.UtcNow,
            ProviderMessageId = $"provider-message-{Guid.NewGuid():N}"
        };

        await repository.AddAsync(suppression, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Act
        var exists = await repository.ExistsAsync(
            normalizedEmail,
            EmailSuppressionReason.HardBounce,
            cancellationToken);

        var differentReasonExists = await repository.ExistsAsync(
            normalizedEmail,
            EmailSuppressionReason.Complaint,
            cancellationToken);

        // Assert
        exists.Should().BeTrue();
        differentReasonExists.Should().BeFalse();
    }

    [Fact]
    public async Task AddAsync_ShouldRejectDuplicateSuppressions()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var email = $"suppression-{Guid.NewGuid():N}@example.com";
        var normalizedEmail = email.Trim().ToUpperInvariant();

        await using var dbContext = fixture.CreateDbContext();

        var repository = new EmailSuppressionRepository(dbContext);

        var firstSuppression = new EmailSuppressionEntity
        {
            Id = Guid.NewGuid(),
            NormalizedEmailAddress = normalizedEmail,
            Reason = EmailSuppressionReason.HardBounce,
            CreatedUtc = DateTime.UtcNow,
            ProviderMessageId = $"provider-message-{Guid.NewGuid():N}"
        };

        var duplicateSuppression = new EmailSuppressionEntity
        {
            Id = Guid.NewGuid(),
            NormalizedEmailAddress = normalizedEmail,
            Reason = EmailSuppressionReason.HardBounce,
            CreatedUtc = DateTime.UtcNow,
            ProviderMessageId = $"provider-message-{Guid.NewGuid():N}"
        };

        // Act
        await repository.AddAsync(firstSuppression, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await repository.AddAsync(duplicateSuppression, cancellationToken);

        // Assert
        var exception = await FluentActions
            .Invoking(() => dbContext.SaveChangesAsync(cancellationToken))
            .Should()
            .ThrowAsync<DbUpdateException>();

        exception.Which.Should().NotBeNull();
    }
}
