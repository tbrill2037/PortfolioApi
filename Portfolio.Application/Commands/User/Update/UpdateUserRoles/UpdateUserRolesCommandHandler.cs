using MediatR;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Application.Commands.User.Update.UpdateUserRoles;

/// <summary>
/// Handles requests to update the roles assigned to existing users.
/// </summary>
public sealed class UpdateUserRolesCommandHandler(IIdentityService identityService) : IRequestHandler<UpdateUserRolesCommand, int>
{
    public async Task<int> Handle(UpdateUserRolesCommand request, CancellationToken cancellationToken)
    {
        // Update the user's assigned roles.
        var updated = await identityService.UpdateUserRolesAsync(
            request.UserName,
            request.Roles);

        return updated ? 1 : 0;
    }
}