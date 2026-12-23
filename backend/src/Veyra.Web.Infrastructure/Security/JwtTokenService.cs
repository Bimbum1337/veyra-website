using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Infrastructure.Security;

public sealed class JwtTokenService : IJwtTokenService
{
    private const string RevokedPrefix = "veyra:revoked_jti:";

    private readonly VeyraOptions _options;
    private readonly IMemoryCache _cache;
    private readonly SymmetricSecurityKey _signingKey;

    public JwtTokenService(IOptions<VeyraOptions> options, IMemoryCache cache)
    {
        _options = options.Value;
        _cache = cache;

        if (string.IsNullOrWhiteSpace(_options.JwtSecret) || _options.JwtSecret.Length < 32)
            throw new InvalidOperationException("Veyra:JwtSecret must be configured and at least 32 characters long.");

        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtSecret));
    }

    public (string Token, DateTime ExpiresAtUtc, string Jti) CreateToken(int jid, string username, string role)
    {
        var jti = Guid.NewGuid().ToString("N");
        var now = DateTime.UtcNow;
        var expires = now.AddHours(_options.JwtExpiryHours > 0 ? _options.JwtExpiryHours : 24);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, jid.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(ClaimTypes.NameIdentifier, jid.ToString()),
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, role),
        };

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.JwtIssuer,
            audience: _options.JwtAudience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires, jti);
    }

    public void RevokeToken(string jti, DateTime expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(jti)) return;
        var ttl = expiresAtUtc - DateTime.UtcNow;
        if (ttl <= TimeSpan.Zero) ttl = TimeSpan.FromMinutes(1);
        _cache.Set(RevokedPrefix + jti, true, ttl);
    }

    public bool IsRevoked(string jti) =>
        !string.IsNullOrWhiteSpace(jti) && _cache.TryGetValue(RevokedPrefix + jti, out _);
}
