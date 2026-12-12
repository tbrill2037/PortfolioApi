using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Dtos;

namespace Portfolio.Application.Queries.Role;

/// <summary>
/// Represents a request to retrieve a role by its identifier.
/// </summary>
public sealed record GetRoleByIdQuery(string RoleId) : IRequest<RoleResponseDto>;

/// <summary>
/// Handles requests to retrieve a role by its identifier.
/// </summary>
public sealed class GetRoleByIdQueryHandler(IIdentityService identityService)
    : IRequestHandler<GetRoleByIdQuery, RoleResponseDto>
{
    public async Task<RoleResponseDto> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await identityService.GetRoleByIdAsync(request.RoleId);

        return new RoleResponseDto
        {
            Id = role.id,
            RoleName = role.roleName
        };
    }
}
