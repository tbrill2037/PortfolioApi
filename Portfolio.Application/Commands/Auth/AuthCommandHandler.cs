using MediatR;
using Portfolio.Application.Common.Exceptions;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.Commands.Auth;

/// <summary>
/// Handles authentication requests by validating user credentials,
/// retrieving user information, and issuing a JWT.
/// </summary>
public sealed class AuthCommandHandler(IIdentityService identityService, ITokenGenerator tokenGenerator)
    : IRequestHandler<AuthCommand, AuthResponseDto>
{
    public async Task<AuthResponseDto> Handle(
        AuthCommand request,
        CancellationToken cancellationToken)
    {
        // Validate the user's credentials.
        var isAuthenticated = await identityService.SigninUserAsync(
            request.UserName,
            request.Password);

        if (!isAuthenticated)
        {
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        // Retrieve the authenticated user's information.
        var userId = await identityService.GetUserIdAsync(request.UserName, cancellationToken);

        var (_, _, userName, _, roles) =
            await identityService.GetUserDetailsAsync(userId, cancellationToken);

        // Generate the user's JWT.
        var token = tokenGenerator.GenerateJWTToken((userId, userName, roles));

        return new AuthResponseDto
        {
            UserId = userId,
            Name = userName,
            Token = token
        };
    }
}