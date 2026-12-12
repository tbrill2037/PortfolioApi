using MediatR;
using Portfolio.Application.Dtos;

namespace Portfolio.Application.Commands.Auth;

/// <summary>
/// Represents a request to authenticate a user and obtain a JWT.
/// </summary>
public sealed class AuthCommand : IRequest<AuthResponseDto>
{
    public required string UserName { get; set; }

    public required string Password { get; set; }
}
