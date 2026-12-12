using MediatR;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Application.Commands.User.Delete;

/// <summary>
/// Handles requests to delete existing application users.
/// </summary>
public sealed class DeleteUserCommandHandler(IIdentityService identityService)
    : IRequestHandler<DeleteUserCommand, int>
{
    public async Task<int> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        // Delete the requested user.
        var deleted = await identityService.DeleteUserAsync(request.Id, cancellationToken);

        return deleted ? 1 : 0;
    }
}
