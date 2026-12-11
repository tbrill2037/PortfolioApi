using MediatR;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.Queries.User;

/// <summary>
/// Represents a request to retrieve detailed user information by identifier.
/// </summary>
public sealed class GetUserDetailsQuery : IRequest<UserDetailsResponseDto>
{
    public required string UserId { get; set; }
}

/// <summary>
/// Handles requests to retrieve detailed user information by identifier.
/// </summary>
public sealed class GetUserDetailsQueryHandler : IRequestHandler<GetUserDetailsQuery, UserDetailsResponseDto>
{
    private readonly IIdentityService _identityService;

    public GetUserDetailsQueryHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<UserDetailsResponseDto> Handle(
        GetUserDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var (userId, fullName, userName, email, roles) =
            await _identityService.GetUserDetailsAsync(request.UserId, cancellationToken);

        return new UserDetailsResponseDto
        {
            Id = userId,
            FullName = fullName,
            UserName = userName,
            Email = email,
            Roles = roles
        };
    }
}