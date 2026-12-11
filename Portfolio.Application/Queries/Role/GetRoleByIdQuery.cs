using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.Queries.Role;

/// <summary>
/// Represents a request to retrieve a role by its identifier.
/// </summary>
public sealed class GetRoleByIdQuery : IRequest<RoleResponseDto>
{
    public required string RoleId { get; set; }
}

/// <summary>
/// Handles requests to retrieve a role by its identifier.
/// </summary>
public sealed class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleResponseDto>
{
    private readonly IIdentityService _identityService;

    public GetRoleByIdQueryHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<RoleResponseDto> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await _identityService.GetRoleByIdAsync(request.RoleId);

        return new RoleResponseDto
        {
            Id = role.id,
            RoleName = role.roleName
        };
    }
}