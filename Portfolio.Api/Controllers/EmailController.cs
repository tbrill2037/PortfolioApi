using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Commands.Email.Contact;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Handles email requests.
/// </summary>
[Route("email")]
[ApiController]
[EnableRateLimiting("EmailRequestPolicy")]
public sealed class EmailController : ControllerBase
{
    private readonly IMediator _mediator;

    public EmailController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("contact")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<ActionResult> QueueContactEmail([FromBody] QueueContactEmailCommand command)
    {
        await _mediator.Send(command);

        return Accepted();
    }
}