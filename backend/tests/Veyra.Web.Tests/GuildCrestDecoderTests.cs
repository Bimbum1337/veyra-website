using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Veyra.Web.Application.Silkroad;
using Xunit;

namespace Veyra.Web.Tests;

public class GuildCrestDecoderTests
{
    [Fact]
    public void ReturnsNullForEmptyInput()
    {
        Assert.Null(GuildCrestDecoder.DecodeToBase64Png(null));
        Assert.Null(GuildCrestDecoder.DecodeToBase64Png([]));
    }

    [Fact]
    public void Decodes256ByteIndexedCrestAndUpscales2x()
    {
        var raw = new byte[256];
        for (int i = 0; i < raw.Length; i++) raw[i] = (byte)(i % 16);

        var dataUrl = GuildCrestDecoder.DecodeToBase64Png(raw);
        Assert.NotNull(dataUrl);
        Assert.StartsWith("data:image/png;base64,", dataUrl);

        var pngBytes = Convert.FromBase64String(dataUrl["data:image/png;base64,".Length..]);
        using var img = Image.Load<Rgba32>(pngBytes);
        Assert.Equal(32, img.Width);
        Assert.Equal(32, img.Height);
    }

    [Fact]
    public void Decodes1024Byte16x16ArgbCrest()
    {
        var raw = new byte[1024];
        for (int i = 0; i < raw.Length; i += 4)
        {
            raw[i] = 0;     // B
            raw[i + 1] = 128; // G
            raw[i + 2] = 255; // R
            raw[i + 3] = 255; // A
        }

        var dataUrl = GuildCrestDecoder.DecodeToBase64Png(raw);
        Assert.NotNull(dataUrl);
        var pngBytes = Convert.FromBase64String(dataUrl["data:image/png;base64,".Length..]);
        using var img = Image.Load<Rgba32>(pngBytes);
        Assert.Equal(32, img.Width);
        Assert.Equal(32, img.Height);
    }

    [Fact]
    public void Decodes4096Byte32x32ArgbCrest()
    {
        var raw = new byte[4096];
        Array.Fill(raw, (byte)200);
        var dataUrl = GuildCrestDecoder.DecodeToBase64Png(raw);
        Assert.NotNull(dataUrl);
        var pngBytes = Convert.FromBase64String(dataUrl["data:image/png;base64,".Length..]);
        using var img = Image.Load<Rgba32>(pngBytes);
        Assert.Equal(32, img.Width);
        Assert.Equal(32, img.Height);
    }

    [Fact]
    public void DecodesStandardPngBlob()
    {
        using var source = new Image<Rgba32>(16, 16, new Rgba32(255, 200, 0, 255));
        using var ms = new MemoryStream();
        source.SaveAsPng(ms);

        var dataUrl = GuildCrestDecoder.DecodeToBase64Png(ms.ToArray());
        Assert.NotNull(dataUrl);
        Assert.StartsWith("data:image/png;base64,", dataUrl);
    }
}
