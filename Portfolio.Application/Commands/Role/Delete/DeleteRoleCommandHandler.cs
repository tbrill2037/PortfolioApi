using MediatR;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Application.Commands.Role.Delete;

/// <summary>
/// Handles requests to delete existing application roles.
/// </summary>
public sealed class DeleteRoleCommandHandler(IIdentityService identityService) : IRequestHandler<DeleteRoleCommand, int>
{
    public async Task<int> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        // Delete the requested role.
        var deleted = await identityService.DeleteRoleAsync(request.RoleId);

        return deleted ? 1 : 0;
    }
}
