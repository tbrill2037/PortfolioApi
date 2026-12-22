using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Dtos;

namespace Portfolio.Application.Queries.User;

/// <summary>
/// Represents a request to retrieve detailed information for all users.
/// </summary>
public sealed record GetAllUsersDetailsQuery : IRequest<List<UserDetailsResponseDto>>;

/// <summary>
/// Handles requests to retrieve detailed information for all users.
/// </summary>
public sealed class GetAllUsersDetailsQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetAllUsersDetailsQuery, List<UserDetailsResponseDto>>
{
    public async Task<List<UserDetailsResponseDto>> Handle(
        GetAllUsersDetailsQuery request,
        CancellationToken cancellationToken
    )
    {
        var users = await identityService.GetAllUsersDetailsAsync();

        return users
            .Select(user => new UserDetailsResponseDto
            {
                Id = user.id,
                FullName = user.userName,
                UserName = user.userName,
                Email = user.email,
                Roles = user.roles,
            })
            .ToList();
    }
}
