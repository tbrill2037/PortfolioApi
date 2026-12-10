
using AutoMapper;
using FluentAssertions;
using Moq;
using Portfolio.Application.Commands.Email.Contact;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Interfaces.Security;
using Portfolio.Application.Common.Models.Email;
using Xunit;

namespace Portfolio.UnitTests.Email;

public sealed class QueueContactEmailCommandHandlerTests
{
    private readonly Mock<IEmailDispatcher> _emailDispatcher = new();
    private readonly Mock<ITurnstileValidator> _turnstileValidator = new();
    private readonly Mock<IMapper> _mapper = new();

    private readonly QueueContactEmailCommandHandler _handler;

    public QueueContactEmailCommandHandlerTests()
    {
        _handler = new QueueContactEmailCommandHandler(
            _emailDispatcher.Object,
            _turnstileValidator.Object,
            _mapper.Object);
    }

    [Fact]
    public async Task Handle_WhenTurnstileVerificationFails_PropagatesExceptionAndDoesNotQueueEmail()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var command = new QueueContactEmailCommand
        {
            Name = "Test User",
            Email = "test@example.com",
            Message = "Test message",
            TurnstileToken = "test-token"
        };

        _turnstileValidator
            .Setup(x => x.ValidateAsync(
                command.TurnstileToken,
                "contact",
                cancellationToken))
            .ThrowsAsync(new HttpRequestException("Cloudflare is unavailable."));

        var act = async () => await _handler.Handle(
            command,
            cancellationToken);

        await act.Should()
            .ThrowAsync<HttpRequestException>()
            .WithMessage("Cloudflare is unavailable.");

        _emailDispatcher.Verify(
            x => x.QueueContactEmailAsync(
                It.IsAny<ContactEmailRequestDTO>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _mapper.Verify(
            x => x.Map<ContactEmailRequestDTO>(It.IsAny<QueueContactEmailCommand>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenTurnstileTokenIsInvalid_ThrowsValidationExceptionAndDoesNotQueueEmail()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var command = new QueueContactEmailCommand
        {
            Name = "Test User",
            Email = "test@example.com",
            Message = "Test message",
            TurnstileToken = "invalid-token"
        };

        _turnstileValidator
            .Setup(x => x.ValidateAsync(
                command.TurnstileToken,
                "contact",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = async () => await _handler.Handle(
            command,
            cancellationToken);

        var exception = await act.Should()
            .ThrowAsync<Portfolio.Application.Common.Exceptions.ValidationException>();

        exception.Which.Errors.Should().ContainKey(nameof(command.TurnstileToken));

        exception.Which.Errors[nameof(command.TurnstileToken)]
            .Should().Contain("Invalid turnstile token.");

        _emailDispatcher.Verify(
            x => x.QueueContactEmailAsync(
                It.IsAny<ContactEmailRequestDTO>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
