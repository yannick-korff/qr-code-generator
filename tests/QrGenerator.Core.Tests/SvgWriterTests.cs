using System.Text.RegularExpressions;

namespace QrGenerator.Core.Tests;

public class SvgWriterTests
{
    private static readonly QrSymbol Symbol = QrSymbol.TryEncode("https://example.com", ErrorCorrection.M)!;

    [Fact]
    public void TheQuietZoneIsAddedOnEverySide()
    {
        var settings = new QrSettings { QuietZone = 2 };
        int size = Symbol.Size + 4;

        string svg = SvgWriter.Write(Symbol, settings);

        Assert.Contains($"viewBox=\"0 0 {size} {size}\"", svg);
        Assert.Contains($"<rect width=\"{size}\" height=\"{size}\"", svg);
    }

    [Fact]
    public void TheChosenColorsAreUsed()
    {
        var settings = new QrSettings { Foreground = new RgbColor(0x12, 0x34, 0x56), Background = new RgbColor(0xff, 0xee, 0xdd) };

        string svg = SvgWriter.Write(Symbol, settings);

        Assert.Contains("fill=\"#ffeedd\"", svg);
        Assert.Contains("fill=\"#123456\"", svg);
    }

    [Fact]
    public void TheSizeIsThePrintWidthInMillimeters()
    {
        string svg = SvgWriter.Write(Symbol, new QrSettings { PrintWidth = 35 });

        Assert.Contains("width=\"35mm\" height=\"35mm\"", svg);
    }

    [Fact]
    public void ATransparentBackgroundIsNotDrawn()
    {
        string svg = SvgWriter.Write(Symbol, new QrSettings { TransparentBackground = true });

        Assert.DoesNotContain("<rect", svg);
        Assert.Contains("<path", svg);
    }

    [Fact]
    public void ALogoIsDrawnOverTheModulesInTheMiddle()
    {
        QrLogo logo = QrLogo.Create("image/png", [1, 2, 3]);
        var settings = new QrSettings { QuietZone = 4, LogoSize = 20 };
        LogoArea area = LogoArea.For(Symbol, settings.LogoSize);

        string svg = SvgWriter.Write(Symbol, settings, logo);

        int start = area.Start + settings.QuietZone;
        Assert.Contains($"<image href=\"{logo.DataUri}\" x=\"{start}\" y=\"{start}\" width=\"{area.Size}\" height=\"{area.Size}\"", svg);
        Assert.True(svg.IndexOf("<path", StringComparison.Ordinal) < svg.IndexOf("<image", StringComparison.Ordinal));
        Assert.Equal(SvgWriter.Write(Symbol, settings).Replace("</svg>", ""), svg[..svg.IndexOf("<image", StringComparison.Ordinal)]);
    }

    [Fact]
    public void WithoutLogoThereIsNoImage()
    {
        Assert.DoesNotContain("<image", SvgWriter.Write(Symbol, new QrSettings()));
    }

    [Fact]
    public void ThePathCoversExactlyTheDarkModules()
    {
        var settings = new QrSettings { QuietZone = 3 };
        string svg = SvgWriter.Write(Symbol, settings);

        var drawn = new bool[Symbol.Size, Symbol.Size];

        foreach (Match run in Regex.Matches(svg, @"M(\d+) (\d+)h(\d+)v1h-\d+z"))
        {
            int x = int.Parse(run.Groups[1].Value) - settings.QuietZone;
            int y = int.Parse(run.Groups[2].Value) - settings.QuietZone;
            int length = int.Parse(run.Groups[3].Value);

            for (int column = x; column < x + length; column++)
            {
                Assert.False(drawn[y, column], "A module is drawn twice.");
                drawn[y, column] = true;
            }
        }

        for (int row = 0; row < Symbol.Size; row++)
        {
            for (int column = 0; column < Symbol.Size; column++)
            {
                Assert.Equal(Symbol.IsDark(column, row), drawn[row, column]);
            }
        }
    }
}
