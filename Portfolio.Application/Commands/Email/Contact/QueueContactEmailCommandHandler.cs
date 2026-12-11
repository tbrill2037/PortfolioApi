using AutoMapper;
using MediatR;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Interfaces.Security;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Exceptions;
using FluentValidation.Results;

namespace Portfolio.Application.Commands.Email.Contact;

/// <summary>
/// Handles Contact Me email requests by mapping the command to the email request model
/// and delegating processing to the email dispatcher.
/// </summary>
public sealed class QueueContactEmailCommandHandler(
    IEmailDispatcher emailDispatcher,
    ITurnstileValidator turnstileValidator,
    IMapper mapper)
    : IRequestHandler<QueueContactEmailCommand>
{
    public async Task Handle(QueueContactEmailCommand request, CancellationToken cancellationToken)
    {
        var isValid = await turnstileValidator.ValidateAsync(
            request.TurnstileToken,
            "contact",
            cancellationToken);

        if (!isValid)
        {
            throw new ValidationException(
                [
                    new ValidationFailure(
                        nameof(request.TurnstileToken),
                        "Invalid turnstile token.")
                ]    
            );
        }

        var contactEmailRequest = mapper.Map<ContactEmailRequest>(request);

        await emailDispatcher.QueueContactEmailAsync(contactEmailRequest, cancellationToken);
    }
}