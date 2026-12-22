using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Dtos;

namespace Portfolio.Application.Queries.User;

/// <summary>
/// Represents a request to retrieve detailed user information by username.
/// </summary>
public sealed record GetUserDetailsByUserNameQuery(string UserName) : IRequest<UserDetailsResponseDto>;

/// <summary>
/// Handles requests to retrieve detailed user information by username.
/// </summary>
public sealed class GetUserDetailsByUserNameQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetUserDetailsByUserNameQuery, UserDetailsResponseDto>
{
    public async Task<UserDetailsResponseDto> Handle(
        GetUserDetailsByUserNameQuery request,
        CancellationToken cancellationToken
    )
    {
        var (userId, fullName, userName, email, roles) = await identityService.GetUserDetailsByUserNameAsync(
            request.UserName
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
