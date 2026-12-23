using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Infrastructure.Security;
using Xunit;

namespace Veyra.Web.Tests;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService() => new(
        Options.Create(new VeyraOptions
        {
            JwtSecret = "unit-test-secret-key-at-least-32-chars-long-99999",
            JwtIssuer = "test-issuer",
            JwtAudience = "test-audience",
            JwtExpiryHours = 24
        }),
        new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public void CreatesValidTokenWithUniqueJti()
    {
        var svc = CreateService();
        var (t1, exp1, jti1) = svc.CreateToken(42, "Hero", "Admin");
        var (t2, _, jti2) = svc.CreateToken(42, "Hero", "Admin");

        Assert.False(string.IsNullOrWhiteSpace(t1));
        Assert.False(string.IsNullOrWhiteSpace(t2));
        Assert.NotEqual(jti1, jti2);
        Assert.True(exp1 > DateTime.UtcNow.AddHours(23));
        Assert.False(svc.IsRevoked(jti1));
    }

    [Fact]
    public void RevokesJtiAndDetectsRevocation()
    {
        var svc = CreateService();
        var (_, exp, jti) = svc.CreateToken(7, "PlayerOne", "Player");

        Assert.False(svc.IsRevoked(jti));
        svc.RevokeToken(jti, exp);
        Assert.True(svc.IsRevoked(jti));
    }
}
