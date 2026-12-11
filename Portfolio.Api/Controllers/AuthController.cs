using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Commands.Auth;
using Portfolio.Application.DTOs;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Handles authentication requests.
/// </summary>
[Route("[controller]")]
[NonController]
[EnableRateLimiting("AuthPolicy")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) =>
        _mediator = mediator;

    [HttpPost("Login")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AuthResponseDTO), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AuthResponseDTO>> Login([FromBody] AuthCommand command)
    {
        var result = await _mediator.Send(command);

        return Ok(result);
    }
}