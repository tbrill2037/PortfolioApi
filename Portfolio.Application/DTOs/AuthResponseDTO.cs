namespace Portfolio.Application.Dtos;

/// <summary>
/// Represents the data returned after successful authentication.
/// </summary>
public sealed record AuthResponseDto
{
    public required string UserId { get; init; }

    public required string Name { get; init; }

    public required string Token { get; init; }
}
