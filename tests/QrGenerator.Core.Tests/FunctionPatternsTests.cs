namespace QrGenerator.Core.Tests;

public class FunctionPatternsTests
{
    [Theory]
    [InlineData(2, new[] { 6, 18 })]
    [InlineData(7, new[] { 6, 22, 38 })]
    [InlineData(14, new[] { 6, 26, 46, 66 })]
    [InlineData(32, new[] { 6, 34, 60, 86, 112, 138 })]
    [InlineData(36, new[] { 6, 24, 50, 76, 102, 128, 154 })]
    [InlineData(40, new[] { 6, 30, 58, 86, 114, 142, 170 })]
    public void TheAlignmentPatternsAreWhereTheStandardPutsThem(int version, int[] expected)
    {
        Assert.Equal(expected, FunctionPatterns.AlignmentCenters(version));
    }

    [Fact]
    public void VersionOneHasNoAlignmentPattern()
    {
        Assert.Empty(FunctionPatterns.AlignmentCenters(1));
    }

    /// <summary>
    /// The standard gives the number of modules that hold data and error correction for each version.
    /// All others belong to the function patterns and the format and version information.
    /// The formula reproduces the table of ISO/IEC 18004 (as in Project Nayuki's QR Code generator).
    /// </summary>
    [Fact]
    public void AllModulesThatHoldNoDataAreFound()
    {
        for (int version = 1; version <= 40; version++)
        {
            int size = version * 4 + 17;
            int functionModules = 0;

            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    functionModules += FunctionPatterns.Contains(version, column, row) ? 1 : 0;
                }
            }

            Assert.True(size * size - functionModules == DataModules(version), $"Version {version}");
        }
    }

    [Fact]
    public void TheTimingPatternsAndFindersBelongToThem()
    {
        QrSymbol symbol = QrSymbol.TryEncode("https://example.com", ErrorCorrection.H)!;

        Assert.True(FunctionPatterns.Contains(symbol, 0, 0));
        Assert.True(FunctionPatterns.Contains(symbol, 8, 8));
        Assert.True(FunctionPatterns.Contains(symbol, symbol.Size - 1, 8));
        Assert.True(FunctionPatterns.Contains(symbol, 6, symbol.Size / 2));
        Assert.True(FunctionPatterns.Contains(symbol, symbol.Size / 2, 6));
        Assert.False(FunctionPatterns.Contains(symbol, symbol.Size - 1, symbol.Size - 1));
    }

    private static int DataModules(int version)
    {
        int modules = (16 * version + 128) * version + 64;

        if (version >= 2)
        {
            int alignmentCount = version / 7 + 2;
            modules -= (25 * alignmentCount - 10) * alignmentCount - 55;

            if (version >= 7)
            {
                modules -= 36;
            }
        }

        return modules;
    }
}
