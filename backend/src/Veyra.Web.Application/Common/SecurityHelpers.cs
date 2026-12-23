using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Veyra.Web.Application.Common;

public static partial class SecurityHelpers
{
    [GeneratedRegex(@"^[a-zA-Z0-9_]{3,24}$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public static string ComputeMd5Hex(string input)
    {
        var bytes = MD5.HashData(Encoding.ASCII.GetBytes(input));
        return Convert.ToHexStringLower(bytes);
    }

    public static bool FixedTimeEqualsIgnoreCase(string a, string b)
    {
        var bytesA = Encoding.ASCII.GetBytes(a.Trim().ToLowerInvariant());
        var bytesB = Encoding.ASCII.GetBytes(b.Trim().ToLowerInvariant());
        return bytesA.Length == bytesB.Length && CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }

    public static (string PlainToken, byte[] HashBytes) GenerateUrlSafeToken(int byteLength = 32)
    {
        var raw = RandomNumberGenerator.GetBytes(byteLength);
        var plain = Convert.ToBase64String(raw)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(plain));
        return (plain, hash);
    }

    public static byte[] HashToken(string plainToken) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(plainToken.Trim()));

    public static byte[] HashIpAddress(string? ip)
    {
        var normalized = string.IsNullOrWhiteSpace(ip) ? "unknown" : ip.Trim();
        return SHA256.HashData(Encoding.UTF8.GetBytes($"veyra-ip:{normalized}"));
    }

    public static bool IsValidUsername(string? username) =>
        !string.IsNullOrWhiteSpace(username) && UsernameRegex().IsMatch(username.Trim());

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Trim().Length <= 255 && EmailRegex().IsMatch(email.Trim());

    public static bool IsValidPassword(string? password) =>
        !string.IsNullOrEmpty(password) && password.Length is >= 6 and <= 64;

    public static string SanitizeIpv4(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) return "127.0.0.1";
        var trimmed = ip.Trim();
        if (trimmed == "::1") return "127.0.0.1";
        if (trimmed.StartsWith("::ffff:", StringComparison.OrdinalIgnoreCase))
            trimmed = trimmed[7..];
        return trimmed.Length <= 15 ? trimmed : "127.0.0.1";
    }

    public static string DetermineRole(byte secPrimary, byte secContent)
    {
        if (secPrimary == 1 && secContent == 1) return "Admin";
        if (secPrimary == 11 && secContent == 11) return "Reseller";
        return "Player";
    }
}
