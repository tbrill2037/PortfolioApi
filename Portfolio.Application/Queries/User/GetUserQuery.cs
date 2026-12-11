using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.Queries.User;

/// <summary>
/// Represents a request to retrieve all users.
/// </summary>
public sealed record GetUserQuery : IRequest<List<UserResponseDto>>;

/// <summary>
/// Handles requests to retrieve all users.
/// </summary>
public sealed class GetUserQueryHandler(IIdentityService identityService) : IRequestHandler<GetUserQuery, List<UserResponseDto>>
{
    public async Task<List<UserResponseDto>> Handle(
        GetUserQuery request,
        CancellationToken cancellationToken)
    {
        var users = await identityService.GetAllUsersAsync();

        return users
            .Select(user => new UserResponseDto
            {
                Id = user.id,
                FullName = user.fullName,
                UserName = user.userName,
                Email = user.email
            })
            .ToList();
    }
}