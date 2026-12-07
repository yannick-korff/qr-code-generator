namespace QrGenerator.Core.Tests;

public class LogoAreaTests
{
    private static QrSymbol SymbolOfVersion(int version)
    {
        // Each version holds a bit more text with level H, so a growing text gives every version once.
        for (int length = 1; length < 1300; length++)
        {
            QrSymbol symbol = QrSymbol.TryEncode(new string('x', length), ErrorCorrection.H)!;

            if (symbol.Version == version)
            {
                return symbol;
            }
        }

        throw new InvalidOperationException($"No text gives version {version}.");
    }

    [Theory]
    [InlineData(5, 20)]
    [InlineData(10, 25)]
    [InlineData(25, 10)]
    public void TheAreaLiesExactlyInTheMiddle(int version, int sizePercent)
    {
        QrSymbol symbol = SymbolOfVersion(version);

        LogoArea area = LogoArea.For(symbol, sizePercent);

        Assert.Equal(symbol.Size, 2 * area.Start + area.Size);
    }

    [Fact]
    public void TheAreaNeverTouchesTheBorderThatScannersNeed()
    {
        foreach (int version in new[] { 1, 2, 3, 5, 7, 10, 20, 40 })
        {
            QrSymbol symbol = version == 40 ? QrSymbol.TryEncode(new string('x', 1273), ErrorCorrection.H)! : SymbolOfVersion(version);

            foreach (int sizePercent in QrSettings.LogoSizes)
            {
                LogoArea area = LogoArea.For(symbol, sizePercent);

                Assert.True(area.Start >= 9, $"Version {version}, {sizePercent} %: starts at {area.Start}");
                Assert.True(area.Start + area.Size <= symbol.Size - 9, $"Version {version}, {sizePercent} %: ends at {area.Start + area.Size}");
                Assert.True(area.Size >= 1);
            }
        }
    }

    [Fact]
    public void TheAreaContainsItsModules()
    {
        var area = new LogoArea(10, 9);

        Assert.True(area.Contains(10, 18));
        Assert.False(area.Contains(19, 10));
        Assert.False(area.Contains(9, 10));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    [InlineData(25)]
    [InlineData(32)]
    public void ACodeWithACompletelyDarkLogoAreaIsStillRead(int version)
    {
        string text = $"https://example.com/{new string('a', 3 * version)}";

        foreach (int sizePercent in QrSettings.LogoSizes)
        {
            QrSymbol symbol = QrSymbol.TryEncode(text, ErrorCorrection.H)!;
            LogoArea area = LogoArea.For(symbol, sizePercent);

            Assert.Equal(text, QrReader.Read(symbol, area));
        }
    }
}
