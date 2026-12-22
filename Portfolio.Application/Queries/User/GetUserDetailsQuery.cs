using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Dtos;

namespace Portfolio.Application.Queries.User;

/// <summary>
/// Represents a request to retrieve detailed user information by identifier.
/// </summary>
public sealed record GetUserDetailsQuery(string UserId) : IRequest<UserDetailsResponseDto>;

/// <summary>
/// Handles requests to retrieve detailed user information by identifier.
/// </summary>
public sealed class GetUserDetailsQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetUserDetailsQuery, UserDetailsResponseDto>
{
    public async Task<UserDetailsResponseDto> Handle(GetUserDetailsQuery request, CancellationToken cancellationToken)
    {
        var (userId, fullName, userName, email, roles) = await identityService.GetUserDetailsAsync(
            request.UserId,
            cancellationToken
        );

        return new UserDetailsResponseDto
        {
            Id = userId,
            FullName = fullName,
            UserName = userName,
            Email = email,
            Roles = roles,
        };
    }
}
