using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Ecommerce.API.Authorization;

public sealed class JwtTokens(IConfiguration configuration)
{
    public const int LifetimeSeconds = 900;
    private readonly JwtSettings settings = Settings(configuration);

    public string Create(ClaimsPrincipal principal)
    {
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: principal.Claims.Append(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))),
            notBefore: now,
            expires: now.AddSeconds(LifetimeSeconds),
            signingCredentials: new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static JwtSettings Settings(IConfiguration configuration)
    {
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var encodedKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(encodedKey))
            throw new InvalidOperationException("Jwt:Issuer, Jwt:Audience and Jwt:SigningKey must be configured.");
        byte[] key;
        try { key = Convert.FromBase64String(encodedKey); }
        catch (FormatException e) { throw new InvalidOperationException("Jwt:SigningKey must be Base64.", e); }
        if (key.Length < 32) throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 random bytes.");
        return new(issuer, audience, new SymmetricSecurityKey(key));
    }
}

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key);
