
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ServiceA.Security;

public static class JwtSettings
{
    public const string Issuer = "SCM-4170";
    public const string Audience = "SCM-4170-Clients";

    public static SymmetricSecurityKey GetSigningKey()
    {
        var secret = Environment.GetEnvironmentVariable("SCM_JWT_SECRET");

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "SCM_JWT_SECRET environment variable is missing.");
        }

        return new SymmetricSecurityKey(
            Convert.FromBase64String(secret));
    }

    public static string GenerateToken(string username, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        var credentials = new SigningCredentials(
            GetSigningKey(),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
