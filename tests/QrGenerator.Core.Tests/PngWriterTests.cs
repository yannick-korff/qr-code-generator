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
