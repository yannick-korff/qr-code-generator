using System.Buffers.Binary;
using System.Text;

namespace QrGenerator.Core.Tests;

public class PngWriterTests
{
    private const string Text = "https://example.com";
    private static readonly QrSymbol Symbol = QrSymbol.TryEncode(Text, ErrorCorrection.M)!;

    [Fact]
    public void AScannerReadsThePng()
    {
        byte[] file = PngWriter.Write(Symbol, new QrSettings { PngWidth = 256 });

        Assert.Equal(Text, PngReader.Read(file).ReadQrCode());
    }

    [Fact]
    public void TheImageIsAtMostAsWideAsWanted()
    {
        // Version 2 has 25 modules, with the quiet zone 33. 1024 / 33 gives 31 pixels per module.
        var settings = new QrSettings { PngWidth = 1024 };

        PngReader png = PngReader.Read(PngWriter.Write(Symbol, settings));

        Assert.Equal(2, Symbol.Version);
        Assert.Equal(31, PngWriter.PixelsPerModule(Symbol, settings));
        Assert.Equal(33 * 31, png.Width);
        Assert.Equal(png.Width, png.Height);
        Assert.Equal(png.Width, PngWriter.ImageWidth(Symbol, settings));
    }

    [Fact]
    public void TheLargestCodeStillFitsIntoTheSmallestWidth()
    {
        // Version 40 has 177 modules, with the largest quiet zone 217. At 256 px, this leaves one pixel per module.
        QrSymbol largest = QrSymbol.TryEncode(new string('x', 2953), ErrorCorrection.L)!;
        var settings = new QrSettings { PngWidth = 256, QuietZone = QrSettings.MaximumQuietZone };

        PngReader png = PngReader.Read(PngWriter.Write(largest, settings));

        Assert.Equal(1, PngWriter.PixelsPerModule(largest, settings));
        Assert.Equal(217, png.Width);
    }

    [Fact]
    public void TheQuietZoneHasTheBackgroundColor()
    {
        var settings = new QrSettings { PngWidth = 256, QuietZone = 4 };
        int pixelsPerModule = PngWriter.PixelsPerModule(Symbol, settings);
        int quietZonePixels = 4 * pixelsPerModule;

        PngReader png = PngReader.Read(PngWriter.Write(Symbol, settings));

        Assert.False(png.IsForeground(quietZonePixels - 1, quietZonePixels));
        // The top left corner of the finder pattern starts right after the quiet zone.
        Assert.True(png.IsForeground(quietZonePixels, quietZonePixels));
    }

    [Fact]
    public void AFixedModuleSizeIsUsedForTheCheck()
    {
        PngReader png = PngReader.Read(PngWriter.Write(Symbol, new QrSettings { QuietZone = 4 }, pixelsPerModule: 3));

        Assert.Equal((Symbol.Size + 8) * 3, png.Width);
        Assert.Equal(Text, png.ReadQrCode());
    }

    [Fact]
    public void ThePrintWidthIsAddedToAPngFromTheBrowser()
    {
        var settings = new QrSettings { PngWidth = 1024, PrintWidth = 40 };
        byte[] png = PngWriter.Write(Symbol, settings);

        byte[] changed = PngWriter.SetPrintWidth(png, 80);

        PngReader result = PngReader.Read(changed);
        Assert.Equal(1023 * 1000 / 80, result.PixelsPerMeter, tolerance: 1);
        Assert.Equal(1, CountChunks(changed, "pHYs"));
        Assert.Equal(Text, result.ReadQrCode());
    }

    [Fact]
    public void APngWithoutResolutionGetsOne()
    {
        byte[] png = PngWriter.Write(Symbol, new QrSettings { PngWidth = 256 });
        byte[] withoutResolution = RemoveChunk(png, "pHYs");

        PngReader result = PngReader.Read(PngWriter.SetPrintWidth(withoutResolution, 40));

        Assert.True(result.PixelsPerMeter > 0);
    }

    private static int CountChunks(byte[] png, string type)
    {
        int count = 0;

        for (int position = 8; position < png.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position));
            count += Encoding.ASCII.GetString(png, position + 4, 4) == type ? 1 : 0;
            position += 12 + length;
        }

        return count;
    }

    private static byte[] RemoveChunk(byte[] png, string type)
    {
        var result = new List<byte>(png[..8]);

        for (int position = 8; position < png.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position));

            if (Encoding.ASCII.GetString(png, position + 4, 4) != type)
            {
                result.AddRange(png[position..(position + 12 + length)]);
            }

            position += 12 + length;
        }

        return [.. result];
    }

    [Fact]
    public void ThePaletteHoldsBackgroundAndForeground()
    {
        var foreground = new RgbColor(0x10, 0x20, 0x30);
        var background = new RgbColor(0xf0, 0xe0, 0xd0);
        var settings = new QrSettings { Foreground = foreground, Background = background, PngWidth = 256 };

        PngReader png = PngReader.Read(PngWriter.Write(Symbol, settings));

        Assert.Equal([background, foreground], png.Palette);
    }

    [Fact]
    public void TheImageIsPrintedAtThePrintWidth()
    {
        // 1023 pixels on 40 mm are 25575 pixels per meter, or about 650 dpi.
        var settings = new QrSettings { PngWidth = 1024, PrintWidth = 40 };

        PngReader png = PngReader.Read(PngWriter.Write(Symbol, settings));

        Assert.Equal(1023, png.Width);
        Assert.Equal(25575, png.PixelsPerMeter);
        Assert.Equal(650, PngWriter.DotsPerInch(Symbol, settings));
    }

    [Fact]
    public void OnlyTheBackgroundBecomesTransparent()
    {
        PngReader opaque = PngReader.Read(PngWriter.Write(Symbol, new QrSettings { PngWidth = 256 }));
        PngReader transparent = PngReader.Read(PngWriter.Write(Symbol, new QrSettings { PngWidth = 256, TransparentBackground = true }));

        Assert.Empty(opaque.PaletteOpacity);
        Assert.Equal([0], transparent.PaletteOpacity);
        Assert.Equal(Text, transparent.ReadQrCode());
    }
}
