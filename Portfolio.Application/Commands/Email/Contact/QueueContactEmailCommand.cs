using MediatR;

namespace Portfolio.Application.Commands.Email.Contact;

/// <summary>
/// Represents a request to queue a Contact Email for asynchronous processing.
/// </summary>
public sealed record QueueContactEmailCommand : IRequest
{
    public required string Name { get; init; }

    public required string Email { get; init; }

    public required string Message { get; init; }

    /// <summary>
    /// Cloudflare Turnstile token used to verify the request.
    /// </summary>
    public required string TurnstileToken { get; init; }
}
