namespace Portfolio.Domain.Enums.Email;

/// <summary>
/// Represents the classification of an email bounce.
/// </summary>
public enum EmailBounceType
{
    Unknown = 0,
    Permanent = 1,
    Transient = 2,
    Undetermined = 3,
}
