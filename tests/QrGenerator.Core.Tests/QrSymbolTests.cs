namespace QrGenerator.Core.Tests;

public class QrSymbolTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("HELLO WORLD 123")]
    [InlineData("Grüße aus Köln, 5 € 🙂")]
    public void AScannerReadsTheSameText(string text)
    {
        QrSymbol? symbol = QrSymbol.TryEncode(text, ErrorCorrection.M);

        Assert.NotNull(symbol);
        Assert.Equal(text, QrReader.Read(symbol));
    }

    [Fact]
    public void AScannerReadsAWifiNetwork()
    {
        string payload = new WifiNetwork { Name = "Home;Net", Password = "pa:ss" }.ToPayload();

        Assert.Equal(payload, QrReader.Read(QrSymbol.TryEncode(payload, ErrorCorrection.H)!));
    }

    [Fact]
    public void AShortTextFitsIntoVersion1WithoutQuietZone()
    {
        QrSymbol symbol = QrSymbol.TryEncode("hello", ErrorCorrection.L)!;

        Assert.Equal(1, symbol.Version);
        Assert.Equal(21, symbol.Size);
        // The corner of the top left finder pattern is dark, which would not be the case with a quiet zone.
        Assert.True(symbol.IsDark(0, 0));
    }

    [Fact]
    public void AHigherErrorCorrectionNeedsALargerCode()
    {
        string text = new('x', 100);

        int low = QrSymbol.TryEncode(text, ErrorCorrection.L)!.Version;
        int high = QrSymbol.TryEncode(text, ErrorCorrection.H)!.Version;

        Assert.True(high > low);
    }

    [Fact]
    public void TheChosenErrorCorrectionIsKept()
    {
        Assert.Equal(ErrorCorrection.L, QrSymbol.TryEncode("hello", ErrorCorrection.L)!.ErrorCorrection);
    }

    [Fact]
    public void AHigherErrorCorrectionIsUsedIfTheSizeStaysTheSame()
    {
        // Version 1 holds 17 bytes with L and 7 bytes with H, so "hello" fits with H.
        QrSymbol symbol = QrSymbol.TryEncodeWithHighestErrorCorrection("hello", ErrorCorrection.L)!;

        Assert.Equal(1, symbol.Version);
        Assert.Equal(ErrorCorrection.H, symbol.ErrorCorrection);
        Assert.Equal("hello", QrReader.Read(symbol));
    }

    [Theory]
    [InlineData(ErrorCorrection.L)]
    [InlineData(ErrorCorrection.M)]
    [InlineData(ErrorCorrection.Q)]
    [InlineData(ErrorCorrection.H)]
    public void RaisingNeverMakesTheCodeLargerOrTheErrorCorrectionLower(ErrorCorrection minimum)
    {
        foreach (int length in new[] { 10, 50, 120, 400, 1000 })
        {
            string text = new('x', length);
            QrSymbol smallest = QrSymbol.TryEncode(text, minimum)!;
            QrSymbol raised = QrSymbol.TryEncodeWithHighestErrorCorrection(text, minimum)!;

            Assert.Equal(smallest.Version, raised.Version);
            Assert.True(raised.ErrorCorrection >= minimum);
            Assert.Equal(text, QrReader.Read(raised));
        }
    }

    [Fact]
    public void AFullCodeKeepsItsErrorCorrection()
    {
        QrSymbol? symbol = QrSymbol.TryEncodeWithHighestErrorCorrection(new string('x', 2953), ErrorCorrection.L);

        Assert.Equal(ErrorCorrection.L, symbol!.ErrorCorrection);
        Assert.Null(QrSymbol.TryEncodeWithHighestErrorCorrection(new string('x', 2954), ErrorCorrection.L));
    }

    [Fact]
    public void ATextLongerThanVersion40IsRejected()
    {
        // Version 40 with error correction L holds at most 2953 bytes.
        Assert.NotNull(QrSymbol.TryEncode(new string('x', 2953), ErrorCorrection.L));
        Assert.Null(QrSymbol.TryEncode(new string('x', 2954), ErrorCorrection.L));
    }
}
