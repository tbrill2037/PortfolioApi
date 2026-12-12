using MediatR;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Application.Commands.Role.Create;

/// <summary>
/// Handles requests to create new application roles.
/// </summary>
public sealed class RoleCreateCommandHandler(IIdentityService identityService) : IRequestHandler<RoleCreateCommand, int>
{
    public async Task<int> Handle(RoleCreateCommand request, CancellationToken cancellationToken)
    {
        // Create the requested role.
        var created = await identityService.CreateRoleAsync(request.RoleName);

        return created ? 1 : 0;
    }
}
