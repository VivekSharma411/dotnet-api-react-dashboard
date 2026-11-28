using System.Security.Claims;
using System.Text;
using Inventory.Api.Domain;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Inventory.Api.Auth;

public sealed class JwtOptions
{
    public required string Issuer { get; init; }
    public required string Audience { get; init; }

    /// <summary>HMAC signing key. At least 32 characters; override in production via Jwt__Key.</summary>
    public required string Key { get; init; }

    public int ExpiresMinutes { get; init; } = 120;

    public SymmetricSecurityKey SigningKey() => new(Encoding.UTF8.GetBytes(Key));
}

public static class ClaimNames
{
    public const string Name = "name";
    public const string Email = "email";
    public const string Role = "role";
}

public sealed class JwtTokenService(JwtOptions options, TimeProvider clock)
{
    private readonly JsonWebTokenHandler _handler = new();

    public (string Token, DateTime ExpiresAt) CreateToken(User user)
    {
        var expires = clock.GetUtcNow().UtcDateTime.AddMinutes(options.ExpiresMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimNames.Email, user.Email),
                new Claim(ClaimNames.Name, user.Name),
                new Claim(ClaimNames.Role, user.Role),
            ]),
            SigningCredentials = new SigningCredentials(options.SigningKey(), SecurityAlgorithms.HmacSha256),
        };
        return (_handler.CreateToken(descriptor), expires);
    }
}
