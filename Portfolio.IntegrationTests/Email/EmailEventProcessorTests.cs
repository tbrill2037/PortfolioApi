
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Data;
using Portfolio.Infra.Repository.Email;
using Portfolio.Infra.Services.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailEventProcessorTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task ProcessAsync_ShouldPersistEventAndUpdateEmailStatus()
    {
        // Arrange
        const string providerMessageId = "provider-message-1";
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            EventType = EmailEventType.Delivery,
            RawPayload = """{"event":"delivery"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var persistedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == email.Id, cancellationToken);

        var persistedEvent = await verificationContext.EmailEvents
            .AsNoTracking()
            .SingleAsync(
                x => x.ProviderMessageId == providerMessageId
                     && x.EventType == EmailEventType.Delivery,
                cancellationToken);

        persistedEmail.Status.Should().Be(EmailStatus.Delivered);

        persistedEvent.EmailMessageId.Should().Be(email.Id);
        persistedEvent.ProviderMessageId.Should().Be(providerMessageId);
        persistedEvent.EventType.Should().Be(EmailEventType.Delivery);
        persistedEvent.PayloadJson.Should().Be("""{"event":"delivery"}""");
    }

    [Fact]
    public async Task ProcessAsync_ShouldIgnoreAlreadyProcessedEvent()
    {
        // Arrange
        const string providerMessageId = "provider-message-duplicate";
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            TransportMessageId = "transport-message-id",
            EventType = EmailEventType.Delivery,
            RawPayload = """{"event":"delivery"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var eventCount = await verificationContext.EmailEvents
            .CountAsync(
                x => x.ProviderMessageId == providerMessageId
                     && x.EventType == EmailEventType.Delivery,
                cancellationToken);

        eventCount.Should().Be(1);
    }

    [Fact]
    public async Task ProcessAsync_ShouldIgnoreEventWhenEmailDoesNotExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = $"missing-email-{Guid.NewGuid():N}",
            EventType = EmailEventType.Delivery,
            RawPayload = """{"event":"delivery"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var eventCount = await verificationContext.EmailEvents
            .CountAsync(
                x => x.ProviderMessageId == emailEvent.ProviderMessageId,
                cancellationToken);

        eventCount.Should().Be(0);
    }

    [Fact]
    public async Task ProcessAsync_ShouldRecordEventWithoutChangingStatusWhenTransitionIsInvalid()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string providerMessageId = "provider-message-invalid-transition";

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            EventType = EmailEventType.Open,
            RawPayload = """{"event":"open"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var persistedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == email.Id, cancellationToken);

        var persistedEvent = await verificationContext.EmailEvents
            .AsNoTracking()
            .SingleAsync(
                x => x.ProviderMessageId == providerMessageId,
                cancellationToken);

        persistedEmail.Status.Should().Be(EmailStatus.Sent);
        persistedEvent.EventType.Should().Be(EmailEventType.Open);
    }

    [Fact]
    public async Task ProcessAsync_ShouldUpdateSentEmailToBounced()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string providerMessageId = "provider-message-bounce";

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            EventType = EmailEventType.Bounce,
            BounceType = EmailBounceType.Permanent,
            RawPayload = """{"event":"bounce"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var persistedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == email.Id, cancellationToken);

        persistedEmail.Status.Should().Be(EmailStatus.Bounced);

        var suppression = await verificationContext.EmailSuppressions
            .AsNoTracking()
            .SingleAsync(
                x => x.NormalizedEmailAddress == "JOHN.DOE@EXAMPLE.COM"
                     && x.Reason == EmailSuppressionReason.HardBounce,
                cancellationToken);

        suppression.ProviderMessageId.Should().Be(providerMessageId);

        var persistedEvent = await verificationContext.EmailEvents
            .AsNoTracking()
            .SingleAsync(
                x => x.ProviderMessageId == providerMessageId,
                cancellationToken);

        persistedEvent.EventType.Should().Be(EmailEventType.Bounce);
    }

    [Fact]
    public async Task EmailEventRepository_ShouldRejectDuplicateTransportMessages()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string providerMessageId = "provider-message-unique";

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var firstEvent = CreateEvent(
            email.Id,
            providerMessageId,
            "transport-message-duplicate");

        var duplicateEvent = CreateEvent(
            email.Id,
            providerMessageId,
            "transport-message-duplicate");

        // Act
        await dbContext.EmailEvents.AddAsync(firstEvent, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await dbContext.EmailEvents.AddAsync(duplicateEvent, cancellationToken);

        // Assert
        await FluentActions
            .Invoking(() => dbContext.SaveChangesAsync(cancellationToken))
            .Should()
            .ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task ProcessAsync_ShouldCreateComplaintSuppression()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string providerMessageId = "provider-message-complaint";

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            TransportMessageId = "transport-message-complaint",
            EventType = EmailEventType.Complaint,
            RawPayload = """{"event":"complaint"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var suppression = await verificationContext.EmailSuppressions
            .AsNoTracking()
            .SingleAsync(
                x => x.NormalizedEmailAddress == "JOHN.DOE@EXAMPLE.COM"
                     && x.Reason == EmailSuppressionReason.Complaint,
                cancellationToken);

        suppression.ProviderMessageId.Should().Be(providerMessageId);
    }

    [Fact]
    public async Task ProcessAsync_ShouldNotCreateSuppressionForTransientBounce()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string providerMessageId = "provider-message-transient-bounce";
        const string recipientEmail = "transient-bounce@example.com";

        await using var setupContext = fixture.CreateDbContext();

        var email = CreateEmail(providerMessageId);
        email.Recipient = recipientEmail;

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);
        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var processor = CreateProcessor(dbContext);

        var emailEvent = new EmailEvent
        {
            ProviderMessageId = providerMessageId,
            TransportMessageId = "transport-message-transient-bounce",
            EventType = EmailEventType.Bounce,
            BounceType = EmailBounceType.Transient,
            RawPayload = """{"event":"bounce","bounceType":"Transient"}""",
            ReceivedUtc = DateTime.UtcNow
        };

        // Act
        await processor.ProcessAsync(emailEvent, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var suppressionExists = await verificationContext.EmailSuppressions
            .AnyAsync(
                x => x.NormalizedEmailAddress == recipientEmail.ToUpperInvariant(),
                cancellationToken);

        suppressionExists.Should().BeFalse();
    }

    private static EmailMessageEntity CreateEmail(string providerMessageId)
    {
        return new EmailMessageEntity
        {
            Id = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            Recipient = "john.doe@example.com",
            RecipientName = "John Doe",
            Sender = "test@example.com",
            SenderName = "Jane Doe",
            Subject = "Test Email",
            TemplatePath = "ContactMe",
            TemplateType = EmailType.Contact,
            Status = EmailStatus.Sent,
            ProviderMessageId = providerMessageId,
            CreatedUtc = DateTime.UtcNow
        };
    }

    private static EmailEventEntity CreateEvent(
        Guid emailMessageId,
        string providerMessageId,
        string transportMessageId)
    {
        var now = DateTime.UtcNow;

        return new EmailEventEntity
        {
            Id = Guid.NewGuid(),
            EmailMessageId = emailMessageId,
            ProviderMessageId = providerMessageId,
            TransportMessageId = transportMessageId,
            EventType = EmailEventType.Delivery,
            PayloadJson = """{"event":"delivery"}""",
            CreatedUtc = now,
            ReceivedUtc = now
        };
    }

    private static EmailEventProcessor CreateProcessor(ApplicationDbContext dbContext)
    {
        var emailRepository = new EmailRepository(dbContext);
        var eventRepository = new EmailEventRepository(dbContext);
        var suppressionRepository = new EmailSuppressionRepository(dbContext);

        var suppressionService = new EmailSuppressionService(
            suppressionRepository,
            NullLogger<EmailSuppressionService>.Instance);

        return new EmailEventProcessor(
            dbContext,
            emailRepository,
            suppressionService,
            eventRepository,
            NullLogger<EmailEventProcessor>.Instance);
    }
}
