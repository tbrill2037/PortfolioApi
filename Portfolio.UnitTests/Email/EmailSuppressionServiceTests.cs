
using Microsoft.Extensions.Logging;
using Moq;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Enums.Email;
using Portfolio.Infra.Services.Email;
using Xunit;

namespace Portfolio.UnitTests.Email;

public sealed class EmailSuppressionServiceTests
{
    private readonly Mock<IEmailSuppressionRepository> _suppressionRepository = new();
    private readonly Mock<ILogger<EmailSuppressionService>> _logger = new();

    private readonly EmailSuppressionService _sut;

    public EmailSuppressionServiceTests()
    {
        _sut = new EmailSuppressionService(
            _suppressionRepository.Object,
            _logger.Object);
    }

    [Fact]
    public async Task ProcessAsync_PermanentBounce_CreatesHardBounceSuppression()
    {
        // Arrange
        var emailEvent = CreateEmailEvent(
            EmailEventType.Bounce,
            EmailBounceType.Permanent);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                "RECIPIENT@EXAMPLE.COM",
                EmailSuppressionReason.HardBounce,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _sut.ProcessAsync(
            "recipient@example.com",
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.AddAsync(
                It.Is<EmailSuppressionEntity>(s =>
                    s.NormalizedEmailAddress == "RECIPIENT@EXAMPLE.COM" &&
                    s.Reason == EmailSuppressionReason.HardBounce &&
                    s.ProviderMessageId == emailEvent.ProviderMessageId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_Complaint_CreatesComplaintSuppression()
    {
        // Arrange
        var emailEvent = CreateEmailEvent(EmailEventType.Complaint);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                "RECIPIENT@EXAMPLE.COM",
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _sut.ProcessAsync(
            "recipient@example.com",
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.AddAsync(
                It.Is<EmailSuppressionEntity>(s =>
                    s.NormalizedEmailAddress == "RECIPIENT@EXAMPLE.COM" &&
                    s.Reason == EmailSuppressionReason.Complaint),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(EmailBounceType.Transient)]
    [InlineData(EmailBounceType.Undetermined)]
    [InlineData(EmailBounceType.Unknown)]
    public async Task ProcessAsync_NonPermanentBounce_DoesNotCreateSuppression(
        EmailBounceType bounceType)
    {
        // Arrange
        var emailEvent = CreateEmailEvent(
            EmailEventType.Bounce,
            bounceType);

        // Act
        await _sut.ProcessAsync(
            "recipient@example.com",
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _suppressionRepository.Verify(
            x => x.AddAsync(
                It.IsAny<EmailSuppressionEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_AlreadySuppressed_DoesNotCreateDuplicate()
    {
        // Arrange
        var emailEvent = CreateEmailEvent(
            EmailEventType.Bounce,
            EmailBounceType.Permanent);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                "RECIPIENT@EXAMPLE.COM",
                EmailSuppressionReason.HardBounce,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _sut.ProcessAsync(
            "recipient@example.com",
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                "RECIPIENT@EXAMPLE.COM",
                EmailSuppressionReason.HardBounce,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _suppressionRepository.Verify(
            x => x.AddAsync(
                It.IsAny<EmailSuppressionEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(" recipient@example.com ", "RECIPIENT@EXAMPLE.COM")]
    [InlineData("Recipient@Example.Com", "RECIPIENT@EXAMPLE.COM")]
    [InlineData("RECIPIENT@EXAMPLE.COM", "RECIPIENT@EXAMPLE.COM")]
    public async Task ProcessAsync_ValidEvent_NormalizesRecipientAddress(
        string recipientEmail,
        string expectedNormalizedAddress)
    {
        // Arrange
        var emailEvent = CreateEmailEvent(
            EmailEventType.Complaint);

        _suppressionRepository
            .Setup(x => x.ExistsAsync(
                expectedNormalizedAddress,
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _sut.ProcessAsync(
            recipientEmail,
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                expectedNormalizedAddress,
                EmailSuppressionReason.Complaint,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_DeliveryEvent_DoesNotCreateSuppression()
    {
        // Arrange
        var emailEvent = CreateEmailEvent(EmailEventType.Delivery);

        // Act
        await _sut.ProcessAsync(
            "recipient@example.com",
            emailEvent,
            CancellationToken.None);

        // Assert
        _suppressionRepository.Verify(
            x => x.ExistsAsync(
                It.IsAny<string>(),
                It.IsAny<EmailSuppressionReason>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _suppressionRepository.Verify(
            x => x.AddAsync(
                It.IsAny<EmailSuppressionEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static EmailEvent CreateEmailEvent(
        EmailEventType eventType,
        EmailBounceType? bounceType = null)
    {
        return new EmailEvent
        {
            ProviderMessageId = "provider-message-123",
            EventType = eventType,
            BounceType = bounceType,
            RawPayload = "{}",
            ReceivedUtc = DateTime.UtcNow
        };
    }
}
