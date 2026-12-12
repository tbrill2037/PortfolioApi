namespace Portfolio.Application.Dtos;

/// <summary>
/// Represents user information returned by the application.
/// </summary>
public sealed record UserResponseDto
{
    public required string Id { get; init; }

    public required string FullName { get; init; }

    public required string UserName { get; init; }

    public required string Email { get; init; }
}
