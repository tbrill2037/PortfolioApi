using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Serialization;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Repository.Email;
using Portfolio.Infra.Services.Email;
using Portfolio.IntegrationTests.Fixtures;

namespace Portfolio.IntegrationTests.Email;

public sealed class EmailQueueTests(PostgreSqlFixtures fixture) : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task EnqueueAsync_ShouldPersistEmailAndOutboxMessage()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var persistedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == message.Id, cancellationToken);

        var persistedOutbox = await verificationContext.EmailOutboxes
            .AsNoTracking()
            .SingleAsync(x => x.EmailMessageId == message.Id, cancellationToken);

        persistedEmail.Recipient.Should().Be(message.RecipientEmail.Address);
        persistedEmail.Sender.Should().Be(message.SenderEmail.Address);
        persistedEmail.Subject.Should().Be(message.Subject);
        persistedEmail.Status.Should().Be(EmailStatus.Pending);

        persistedOutbox.PayloadJson.Should().NotBeNullOrEmpty();
        persistedOutbox.ProcessedUtc.Should().BeNull();

        notifier.Verify(
            x => x.NotifyAsync(message.Id, cancellationToken),
            Times.Once);

        metricsRecorder.Verify(x => x.EmailQueued(), Times.Once);
    }

    [Fact]
    public async Task EnqueueAsync_ShouldRollbackEmailWhenOutboxPersistenceFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var setupContext = fixture.CreateDbContext();

        await setupContext.EmailOutboxes.AddAsync(new EmailOutboxEntity
        {
            EmailMessageId = message.Id,
            PayloadJson = """{"existing":true}""",
            CreatedUtc = DateTime.UtcNow
        }, cancellationToken);

        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        var act = () => queue.EnqueueAsync(message, cancellationToken);

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();

        await using var verificationContext = fixture.CreateDbContext();

        var emailExists = await verificationContext.EmailMessages
            .AnyAsync(x => x.Id == message.Id, cancellationToken);

        emailExists.Should().BeFalse();

        var outbox = await verificationContext.EmailOutboxes
            .SingleAsync(x => x.EmailMessageId == message.Id, cancellationToken);

        outbox.PayloadJson.Should().Be("""{"existing":true}""");

        notifier.Verify(
            x => x.NotifyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        metricsRecorder.Verify(x => x.EmailQueued(), Times.Never);
    }

    [Fact]
    public async Task EnqueueAsync_ShouldPreserveRecordsWhenNotificationFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        notifier
            .Setup(x => x.NotifyAsync(message.Id, cancellationToken))
            .ThrowsAsync(new InvalidOperationException("Notification failed."));

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        var act = () => queue.EnqueueAsync(message, cancellationToken);

        // Assert
        await act.Should().NotThrowAsync();

        await using var verificationContext = fixture.CreateDbContext();

        (await verificationContext.EmailMessages
            .AnyAsync(x => x.Id == message.Id, cancellationToken))
            .Should().BeTrue();

        (await verificationContext.EmailOutboxes
            .AnyAsync(x => x.EmailMessageId == message.Id, cancellationToken))
            .Should().BeTrue();

        notifier.Verify(
            x => x.NotifyAsync(message.Id, cancellationToken),
            Times.Once);

        metricsRecorder.Verify(x => x.EmailQueued(), Times.Once());
    }

    [Fact]
    public async Task EnqueueAsync_ShouldNotifyAfterTransactionCommits()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        notifier
            .Setup(x => x.NotifyAsync(message.Id, cancellationToken))
            .Returns(async () =>
            {
                await using var verificationContext = fixture.CreateDbContext();

                (await verificationContext.EmailMessages
                    .AnyAsync(x => x.Id == message.Id, cancellationToken))
                    .Should().BeTrue();

                (await verificationContext.EmailOutboxes
                    .AnyAsync(x => x.EmailMessageId == message.Id, cancellationToken))
                    .Should().BeTrue();
            });

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        notifier.Verify(
            x => x.NotifyAsync(message.Id, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task EnqueueAsync_GeneratesId_WhenMessageIdIsEmpty()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        var email = await dbContext.EmailMessages
            .SingleAsync(x => x.CorrelationId == message.CorrelationId, cancellationToken);

        var outbox = await dbContext.EmailOutboxes
            .SingleAsync(x => x.EmailMessageId == email.Id, cancellationToken);

        var queuedMessage = JsonSerializer.Deserialize<EmailMessage>(
            outbox.PayloadJson,
            JsonSerializerOptionsDefaults.Default);

        outbox.EmailMessageId.Should().Be(email.Id);
        outbox.EmailMessageId.Should().NotBe(Guid.Empty);

        queuedMessage.Should().NotBeNull();
        queuedMessage!.Id.Should().Be(email.Id);

        notifier.Verify(x => x.NotifyAsync(email.Id, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task EnqueueAsync_GeneratesCorrelationId_WhenCorrelationIdIsEmpty()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        var email = await dbContext.EmailMessages
            .SingleAsync(x => x.Id == message.Id, cancellationToken);

        var outbox = await dbContext.EmailOutboxes
            .SingleAsync(x => x.EmailMessageId == email.Id, cancellationToken);

        var queuedMessage = JsonSerializer.Deserialize<EmailMessage>(
            outbox.PayloadJson,
            JsonSerializerOptionsDefaults.Default);

        email.CorrelationId.Should().NotBe(Guid.Empty);

        queuedMessage.Should().NotBeNull();
        queuedMessage!.CorrelationId.Should().Be(email.CorrelationId);
    }

    [Fact]
    public async Task EnqueueAsync_PreservesId_WhenMessageIdIsProvided()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var expectedId = Guid.NewGuid();

        var message = new EmailMessage
        {
            Id = expectedId,
            CorrelationId = Guid.NewGuid(),
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        var email = await dbContext.EmailMessages
            .SingleAsync(x => x.Id == expectedId, cancellationToken);

        var outbox = await dbContext.EmailOutboxes
            .SingleAsync(x => x.EmailMessageId == expectedId, cancellationToken);

        email.Id.Should().Be(expectedId);
        outbox.EmailMessageId.Should().Be(expectedId);

        var queuedMessage = JsonSerializer.Deserialize<EmailMessage>(
            outbox.PayloadJson,
            JsonSerializerOptionsDefaults.Default);

        queuedMessage.Should().NotBeNull();
        queuedMessage!.Id.Should().Be(expectedId);

        notifier.Verify(
            x => x.NotifyAsync(expectedId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task EnqueueAsync_PreservesCorrelationId_WhenCorrelationIdIsProvided()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var expectedCorrelationId = Guid.NewGuid();

        var message = new EmailMessage
        {
            Id = Guid.NewGuid(),
            CorrelationId = expectedCorrelationId,
            RecipientEmail = new EmailAddress(
                Address: "recipient@example.com",
                DisplayName: "Recipient"),
            SenderEmail = new EmailAddress(
                Address: "sender@example.com",
                DisplayName: "Sender"),
            Subject = "Integration test",
            TemplateType = EmailType.Contact,
            TemplatePath = "emails/contact.scriban",
            Resources = []
        };

        await using var dbContext = fixture.CreateDbContext();

        var notifier = new Mock<IEmailOutboxNotifier>();
        var metricsRecorder = new Mock<IMetricsRecorder>();

        var queue = new EmailQueue(
            new EmailRepository(dbContext),
            new EmailOutboxRepository(dbContext),
            dbContext,
            new HttpContextAccessor(),
            notifier.Object,
            metricsRecorder.Object,
            NullLogger<EmailQueue>.Instance);

        // Act
        await queue.EnqueueAsync(message, cancellationToken);

        // Assert
        var email = await dbContext.EmailMessages
            .SingleAsync(x => x.Id == message.Id, cancellationToken);

        var outbox = await dbContext.EmailOutboxes
            .SingleAsync(x => x.EmailMessageId == email.Id, cancellationToken);

        email.CorrelationId.Should().Be(expectedCorrelationId);

        var queuedMessage = JsonSerializer.Deserialize<EmailMessage>(
            outbox.PayloadJson,
            JsonSerializerOptionsDefaults.Default);

        queuedMessage.Should().NotBeNull();
        queuedMessage!.CorrelationId.Should().Be(expectedCorrelationId);
    }
}
