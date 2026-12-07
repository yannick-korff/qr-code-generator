namespace QrGenerator.Core.Tests;

public class QrSettingsTests
{
    [Theory]
    [InlineData(-3, 0)]
    [InlineData(4, 4)]
    [InlineData(500, QrSettings.MaximumQuietZone)]
    public void TheQuietZoneStaysInItsRange(int wanted, int expected)
    {
        var settings = new QrSettings { QuietZone = wanted };

        Assert.Equal(expected, settings.QuietZone);
    }

    [Theory]
    [InlineData(512, 512)]
    [InlineData(1000, 1024)]
    [InlineData(10, 256)]
    [InlineData(100000, 2048)]
    public void ThePngWidthIsOneOfTheOfferedWidths(int wanted, int expected)
    {
        var settings = new QrSettings { PngWidth = wanted };

        Assert.Equal(expected, settings.PngWidth);
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(12, 10)]
    [InlineData(0, 10)]
    [InlineData(90, 35)]
    public void TheLogoSizeIsOneOfTheOfferedSizes(int wanted, int expected)
    {
        var settings = new QrSettings { LogoSize = wanted };

        Assert.Equal(expected, settings.LogoSize);
    }

    [Fact]
    public void BlackOnWhiteNeedsNoWarning()
    {
        Assert.Equal(ColorWarning.None, new QrSettings().CheckColors());
    }

    [Fact]
    public void SimilarColorsAreWarnedAbout()
    {
        var settings = new QrSettings { Foreground = new RgbColor(150, 150, 150), Background = RgbColor.White };

        Assert.Equal(ColorWarning.LowContrast, settings.CheckColors());
    }

    [Fact]
    public void LightModulesOnADarkBackgroundAreWarnedAbout()
    {
        var settings = new QrSettings { Foreground = RgbColor.White, Background = RgbColor.Black };

        Assert.Equal(ColorWarning.Inverted, settings.CheckColors());
    }
}
