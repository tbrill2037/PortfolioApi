namespace Portfolio.Application.Common.Interfaces;

/// <summary>
/// Generates authentication tokens for authenticated users.
/// </summary>
public interface ITokenGenerator
{
    string GenerateJWTToken((string userId, string userName, IList<string> roles) userDetails);
}
