using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Veyra.Web.Application.Silkroad;

/// <summary>
/// Cross-platform Silkroad guild/union crest decoder built on SixLabors.ImageSharp (zero System.Drawing).
/// Supports:
/// - 256-byte 16x16 indexed palette (SRO default: vertical flip + 2x upscale to 32x32)
/// - 1024-byte 16x16 BGRA/ARGB raw pixels
/// - 4096-byte 32x32 BGRA/ARGB raw pixels
/// - Standard PNG/BMP/JPEG/GIF/WebP blobs
/// </summary>
public static class GuildCrestDecoder
{
    public static string? DecodeToBase64Png(byte[]? crestBytes)
    {
        if (crestBytes is null || crestBytes.Length == 0)
            return null;

        try
        {
            // Check standard image magic bytes first (PNG, BMP, JPEG, GIF)
            if (IsStandardImage(crestBytes))
            {
                using var loaded = Image.Load<Rgba32>(crestBytes);
                return ToBase64Png(loaded);
            }

            if (crestBytes.Length == 256)
                return Decode256ByteIndexed(crestBytes);

            if (crestBytes.Length == 1024)
                return DecodeRawArgb(crestBytes, 16, 16, upscale: true);

            if (crestBytes.Length == 4096)
                return DecodeRawArgb(crestBytes, 32, 32, upscale: false);

            // Fallback: try generic ImageSharp decode (e.g., WebP or headerless variations)
            using var fallback = Image.Load<Rgba32>(crestBytes);
            return ToBase64Png(fallback);
        }
        catch
        {
            return null;
        }
    }

    private static string Decode256ByteIndexed(byte[] data)
    {
        const int size = 16;
        using var img = new Image<Rgba32>(size, size);

        // SRO 256-byte crest is stored bottom-up (vertical flip needed) with palette indices 0..255
        for (int y = 0; y < size; y++)
        {
            int flippedY = size - 1 - y;
            for (int x = 0; x < size; x++)
            {
                byte idx = data[y * size + x];
                img[x, flippedY] = PaletteIndexToRgba(idx);
            }
        }

        // Upscale 2x with nearest-neighbor to preserve crisp pixel art
        img.Mutate(ctx => ctx.Resize(size * 2, size * 2, KnownResamplers.NearestNeighbor));
        return ToBase64Png(img);
    }

    private static string DecodeRawArgb(byte[] data, int width, int height, bool upscale)
    {
        using var img = new Image<Rgba32>(width, height);
        int offset = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte b = data[offset++];
                byte g = data[offset++];
                byte r = data[offset++];
                byte a = data[offset++];
                img[x, y] = new Rgba32(r, g, b, a);
            }
        }

        if (upscale)
            img.Mutate(ctx => ctx.Resize(width * 2, height * 2, KnownResamplers.NearestNeighbor));

        return ToBase64Png(img);
    }

    private static Rgba32 PaletteIndexToRgba(byte idx)
    {
        if (idx == 0)
            return new Rgba32(0, 0, 0, 0);

        // Deterministic Silkroad 16-level RGB cube / classic grayscale mapping:
        // Index 0 = transparent; indices 1..15 = standard primaries; 16..231 = 6x6x6 cube; 232..255 = grayscale
        if (idx < 16)
        {
            return idx switch
            {
                1 => new Rgba32(128, 0, 0, 255),
                2 => new Rgba32(0, 128, 0, 255),
                3 => new Rgba32(128, 128, 0, 255),
                4 => new Rgba32(0, 0, 128, 255),
                5 => new Rgba32(128, 0, 128, 255),
                6 => new Rgba32(0, 128, 128, 255),
                7 => new Rgba32(192, 192, 192, 255),
                8 => new Rgba32(128, 128, 128, 255),
                9 => new Rgba32(255, 0, 0, 255),
                10 => new Rgba32(0, 255, 0, 255),
                11 => new Rgba32(255, 255, 0, 255),
                12 => new Rgba32(0, 0, 255, 255),
                13 => new Rgba32(255, 0, 255, 255),
                14 => new Rgba32(0, 255, 255, 255),
                15 => new Rgba32(255, 255, 255, 255),
                _ => new Rgba32(0, 0, 0, 255)
            };
        }

        if (idx < 232)
        {
            int c = idx - 16;
            byte r = (byte)((c / 36) * 51);
            byte g = (byte)(((c / 6) % 6) * 51);
            byte b = (byte)((c % 6) * 51);
            return new Rgba32(r, g, b, 255);
        }

        byte gray = (byte)(8 + (idx - 232) * 10);
        return new Rgba32(gray, gray, gray, 255);
    }

    private static bool IsStandardImage(byte[] data)
    {
        if (data.Length < 4) return false;
        // PNG: 89 50 4E 47
        if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47) return true;
        // BMP: 42 4D
        if (data[0] == 0x42 && data[1] == 0x4D) return true;
        // JPEG: FF D8 FF
        if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return true;
        // GIF: 47 49 46 38
        if (data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x38) return true;
        return false;
    }

    private static string ToBase64Png(Image<Rgba32> img)
    {
        using var ms = new MemoryStream();
        img.SaveAsPng(ms);
        return $"data:image/png;base64,{Convert.ToBase64String(ms.ToArray())}";
    }
}
