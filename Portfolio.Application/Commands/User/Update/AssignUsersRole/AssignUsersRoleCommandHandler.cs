using MediatR;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Application.Commands.User.Update.AssignUsersRole;

/// <summary>
/// Handles requests to assign application roles to users.
/// </summary>
public sealed class AssignUsersRoleCommandHandler(IIdentityService identityService)
    : IRequestHandler<AssignUsersRoleCommand, int>
{
    public async Task<int> Handle(AssignUsersRoleCommand request, CancellationToken cancellationToken)
    {
        // Assign the requested roles to the user.
        var assigned = await identityService.AssignUserToRoleAsync(
            request.UserName,
            request.Roles,
            cancellationToken);

        return assigned ? 1 : 0;
    }
}
