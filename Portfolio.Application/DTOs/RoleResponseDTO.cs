namespace Portfolio.Application.Dtos;

/// <summary>
/// Represents role information returned by the application.
/// </summary>
public sealed record RoleResponseDto
{
    public required string Id { get; init; }

    public required string RoleName { get; init; }
}
