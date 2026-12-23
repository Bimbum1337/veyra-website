using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Infrastructure.Security;

/// <summary>
/// Pure cross-platform cryptographic CAPTCHA using SixLabors.ImageSharp with an embedded 5x7 bitmap font.
/// Zero OS font or System.Drawing dependencies.
/// </summary>
public sealed class ImageSharpCaptchaService : ICaptchaService
{
    private const string CachePrefix = "veyra:captcha:";
    private static readonly char[] Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ".ToCharArray();

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['2'] = ["01110", "10001", "00001", "00110", "01000", "10000", "11111"],
        ['3'] = ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
        ['4'] = ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
        ['5'] = ["11111", "10000", "10000", "11110", "00001", "00001", "11110"],
        ['6'] = ["01110", "10000", "10000", "11110", "10001", "10001", "01110"],
        ['7'] = ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
        ['8'] = ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
        ['9'] = ["01110", "10001", "10001", "01111", "00001", "00001", "01110"],
        ['A'] = ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
        ['B'] = ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
        ['C'] = ["01111", "10000", "10000", "10000", "10000", "10000", "01111"],
        ['D'] = ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
        ['E'] = ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
        ['F'] = ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
        ['G'] = ["01111", "10000", "10000", "10111", "10001", "10001", "01111"],
        ['H'] = ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
        ['J'] = ["00111", "00010", "00010", "00010", "10010", "10010", "01100"],
        ['K'] = ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
        ['L'] = ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
        ['M'] = ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
        ['N'] = ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
        ['P'] = ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
        ['Q'] = ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
        ['R'] = ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
        ['S'] = ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
        ['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
        ['U'] = ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
        ['V'] = ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
        ['W'] = ["10001", "10001", "10001", "10101", "10101", "11011", "10001"],
        ['X'] = ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
        ['Y'] = ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
        ['Z'] = ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    };

    private readonly IMemoryCache _cache;

    public ImageSharpCaptchaService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public CaptchaChallenge Generate()
    {
        Span<char> chars = stackalloc char[5];
        for (int i = 0; i < chars.Length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];

        var code = new string(chars);
        var token = Guid.NewGuid().ToString("N");
        _cache.Set(CachePrefix + token, code, TimeSpan.FromMinutes(5));

        var imgBase64 = RenderCaptchaPng(code);
        return new CaptchaChallenge(token, imgBase64);
    }

    public bool ValidateAndConsume(string? token, string? code)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(code))
            return false;

        var key = CachePrefix + token.Trim();
        if (!_cache.TryGetValue(key, out string? expected) || expected is null)
            return false;

        // One-time use
        _cache.Remove(key);
        return SecurityHelpers.FixedTimeEqualsIgnoreCase(expected, code.Trim());
    }

    private static string RenderCaptchaPng(string code)
    {
        const int width = 180;
        const int height = 56;
        using var img = new Image<Rgba32>(width, height, new Rgba32(18, 20, 29, 255));

        // Background noise speckles
        for (int i = 0; i < 160; i++)
        {
            int x = RandomNumberGenerator.GetInt32(width);
            int y = RandomNumberGenerator.GetInt32(height);
            byte c = (byte)RandomNumberGenerator.GetInt32(45, 95);
            img[x, y] = new Rgba32(c, (byte)(c + 10), (byte)(c + 25), 255);
        }

        // Interfering lines
        for (int l = 0; l < 4; l++)
        {
            int x0 = 0;
            int y0 = RandomNumberGenerator.GetInt32(height);
            int x1 = width - 1;
            int y1 = RandomNumberGenerator.GetInt32(height);
            var lineColor = new Rgba32(
                (byte)RandomNumberGenerator.GetInt32(110, 175),
                (byte)RandomNumberGenerator.GetInt32(85, 140),
                (byte)RandomNumberGenerator.GetInt32(45, 90),
                200);
            DrawLine(img, x0, y0, x1, y1, lineColor);
        }

        // Draw 5 glyphs scaled 4x with vertical jitter & gold/amber palette
        const int scale = 4;
        int startX = 16;
        for (int ci = 0; ci < code.Length; ci++)
        {
            if (!Glyphs.TryGetValue(code[ci], out var rows)) continue;
            int jitterY = RandomNumberGenerator.GetInt32(-5, 6);
            int baseY = 14 + jitterY;
            int baseX = startX + ci * 30 + RandomNumberGenerator.GetInt32(-2, 3);
            var color = new Rgba32(
                (byte)RandomNumberGenerator.GetInt32(220, 255),
                (byte)RandomNumberGenerator.GetInt32(175, 225),
                (byte)RandomNumberGenerator.GetInt32(85, 140),
                255);

            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px = baseX + c * scale + sx;
                            int py = baseY + r * scale + sy;
                            if (px >= 0 && px < width && py >= 0 && py < height)
                                img[px, py] = color;
                        }
                    }
                }
            }
        }

        using var ms = new MemoryStream();
        img.SaveAsPng(ms);
        return $"data:image/png;base64,{Convert.ToBase64String(ms.ToArray())}";
    }

    private static void DrawLine(Image<Rgba32> img, int x0, int y0, int x1, int y1, Rgba32 color)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (x0 >= 0 && x0 < img.Width && y0 >= 0 && y0 < img.Height)
                img[x0, y0] = color;
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
}
