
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

public sealed class EmailDeadLetterArchiverTests(PostgreSqlFixtures fixture)
    : IClassFixture<PostgreSqlFixtures>
{
    [Fact]
    public async Task ArchiveAsync_ShouldPersistDeadLetterAndMarkEmailAsDeadLettered()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var emailId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var email = new EmailMessageEntity
        {
            Id = emailId,
            CorrelationId = correlationId,
            Recipient = "test@example.com",
            RecipientName = "Test User",
            Sender = "noreply@example.com",
            SenderName = "Portfolio",
            Subject = "Test email",
            TemplatePath = "emails/test",
            TemplateType = EmailType.Contact,
            Status = EmailStatus.Sent
        };

        await using var dbContext = fixture.CreateDbContext();

        await dbContext.EmailMessages.AddAsync(email, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var archiver = CreateArchiver(dbContext);

        var message = new EmailDeadLetterMessage(
            QueueMessageId: $"queue-message-{Guid.NewGuid():N}",
            Body: "{\"email\":\"test\"}",
            ReceiveCount: 3);

        var emailMessage = CreateEmailMessage(
            emailId,
            correlationId,
            email.Subject,
            email.TemplateType,
            email.TemplatePath);

        var exception = new Exception("Email sending failure");

        // Act
        await archiver.ArchiveAsync(
            message,
            emailMessage,
            exception,
            cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var deadLetter = await verificationContext.EmailDeadLetters
            .AsNoTracking()
            .SingleAsync(
                x => x.QueueMessageId == message.QueueMessageId,
                cancellationToken);

        deadLetter.EmailMessageId.Should().Be(emailId);
        deadLetter.Payload.Should().Be(message.Body);
        deadLetter.FailureReason.Should().Be(exception.Message);
        deadLetter.ExceptionType.Should().Be(exception.GetType().FullName);
        deadLetter.ReceiveCount.Should().Be(3);

        var updatedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == emailId, cancellationToken);

        updatedEmail.Status.Should().Be(EmailStatus.DeadLettered);
        updatedEmail.ErrorMessage.Should().Be(exception.Message);
        updatedEmail.DeadLetteredUtc.Should().NotBeNull();
        updatedEmail.LastErrorUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task ArchiveAsync_WithoutEmail_ShouldPersistDeadLetterWithoutEmailReference()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var dbContext = fixture.CreateDbContext();

        var archiver = CreateArchiver(dbContext);

        var message = new EmailDeadLetterMessage(
            QueueMessageId: $"queue-message-{Guid.NewGuid():N}",
            Body: "{\"email\":\"unknown\"}",
            ReceiveCount: 3);

        // Act
        await archiver.ArchiveAsync(
            message,
            null,
            null,
            cancellationToken);

        // Assert
        await using var verificationContext = fixture.CreateDbContext();

        var deadLetter = await verificationContext.EmailDeadLetters
            .AsNoTracking()
            .SingleAsync(
                x => x.QueueMessageId == message.QueueMessageId,
                cancellationToken);

        deadLetter.EmailMessageId.Should().BeNull();
        deadLetter.Payload.Should().Be(message.Body);
        deadLetter.FailureReason.Should().Be(
            "Message moved to dead letter queue after retries were exhausted.");
        deadLetter.ExceptionType.Should().BeNull();
        deadLetter.ReceiveCount.Should().Be(3);
    }

    [Fact]
    public async Task ArchiveAsync_WhenDeadLetterInsertFails_ShouldRollbackEmailUpdate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var emailId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        const string queueMessageId = "duplicate-queue-id";

        await using var setupContext = fixture.CreateDbContext();

        var email = new EmailMessageEntity
        {
            Id = emailId,
            CorrelationId = correlationId,
            Recipient = "test@example.com",
            RecipientName = "Test User",
            Sender = "noreply@example.com",
            SenderName = "Portfolio",
            Subject = "Test email",
            TemplatePath = "emails/test",
            TemplateType = EmailType.Contact,
            Status = EmailStatus.Sent
        };

        await setupContext.EmailMessages.AddAsync(email, cancellationToken);

        await setupContext.EmailDeadLetters.AddAsync(
            new EmailDeadLetterEntity
            {
                Id = Guid.NewGuid(),
                QueueMessageId = queueMessageId,
                Payload = "{}",
                FailureReason = "Existing failure",
                ReceiveCount = 3,
                CreatedUtc = DateTime.UtcNow
            },
            cancellationToken);

        await setupContext.SaveChangesAsync(cancellationToken);

        await using var dbContext = fixture.CreateDbContext();

        var archiver = CreateArchiver(dbContext);

        var message = new EmailDeadLetterMessage(
            QueueMessageId: queueMessageId,
            Body: "{\"email\":\"test\"}",
            ReceiveCount: 3);

        var emailMessage = CreateEmailMessage(
            emailId,
            correlationId,
            email.Subject,
            email.TemplateType,
            email.TemplatePath);

        // Act
        var act = () => archiver.ArchiveAsync(
            message,
            emailMessage,
            new Exception("Email sending failure"),
            cancellationToken);

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();

        await using var verificationContext = fixture.CreateDbContext();

        var updatedEmail = await verificationContext.EmailMessages
            .AsNoTracking()
            .SingleAsync(x => x.Id == emailId, cancellationToken);

        updatedEmail.Status.Should().Be(EmailStatus.Sent);
        updatedEmail.DeadLetteredUtc.Should().BeNull();

        var deadLetters = await verificationContext.EmailDeadLetters
            .AsNoTracking()
            .Where(x => x.QueueMessageId == queueMessageId)
            .ToListAsync(cancellationToken);

        deadLetters.Should().ContainSingle();
        deadLetters[0].FailureReason.Should().Be("Existing failure");
    }

    private static EmailDeadLetterArchiver CreateArchiver(
        ApplicationDbContext dbContext)
    {
        return new EmailDeadLetterArchiver(
            new EmailDeadLetterRepository(dbContext),
            new EmailRepository(dbContext),
            dbContext,
            NullLogger<EmailDeadLetterArchiver>.Instance);
    }

    private static EmailMessage CreateEmailMessage(
        Guid id,
        Guid correlationId,
        string subject,
        EmailType templateType,
        string templatePath)
    {
        return new EmailMessage
        {
            Id = id,
            CorrelationId = correlationId,
            RecipientEmail = new EmailAddress
            {
                Address = "test@example.com",
                DisplayName = "Test User"
            },
            SenderEmail = new EmailAddress
            {
                Address = "noreply@example.com",
                DisplayName = "Portfolio"
            },
            Subject = subject,
            TemplateType = templateType,
            TemplatePath = templatePath,
            Resources = []
        };
    }
}
