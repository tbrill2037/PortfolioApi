namespace Portfolio.Application.Dtos;

/// <summary>
/// Represents detailed user information returned by the application.
/// </summary>
public sealed record UserDetailsResponseDto
{
    public required string Id { get; init; }

    public required string FullName { get; init; }

    public required string UserName { get; init; }

    public required string Email { get; init; }

    public required IList<string> Roles { get; init; }
}
