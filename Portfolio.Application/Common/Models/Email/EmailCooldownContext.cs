using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Represents the context used when evaluating email request cooldown rules.
/// </summary>
public sealed record EmailCooldownContext
{
    public string? UserId { get; init; }

    public string? EmailAddress { get; init; }

    public string? IpAddress { get; init; }

    public required EmailType EmailType { get; init; }
}
