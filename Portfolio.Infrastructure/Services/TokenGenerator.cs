using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Infra.Services;

/// <summary>
/// Generates JWT authentication tokens for authenticated users.
/// </summary>
public class TokenGenerator(
    string key,
    string issuer,
    string audience,
    double expiryMinutes)
    : ITokenGenerator
{
    /// <summary>
    /// Generates a JWT token containing user identity and role claims.
    /// </summary>
    public string GenerateJWTToken((string userId, string userName, IList<string> roles) userDetails)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
        var (userId, userName, roles) = userDetails;

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userName),
            new Claim(JwtRegisteredClaimNames.Jti, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim("UserId", userId)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.Now.AddMinutes(expiryMinutes),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
