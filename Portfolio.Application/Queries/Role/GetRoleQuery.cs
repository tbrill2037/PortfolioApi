using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.Queries.Role;

/// <summary>
/// Represents a request to retrieve all roles.
/// </summary>
public sealed record GetRoleQuery : IRequest<IList<RoleResponseDto>>;

/// <summary>
/// Handles requests to retrieve all roles.
/// </summary>
public sealed class GetRoleQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetRoleQuery, IList<RoleResponseDto>>
{
    public async Task<IList<RoleResponseDto>> Handle(
        GetRoleQuery request,
        CancellationToken cancellationToken)
    {
        var roles = await identityService.GetRolesAsync();

        return roles
            .Select(role => new RoleResponseDto
            {
                Id = role.id,
                RoleName = role.roleName
            })
            .ToList();
    }
}