namespace QrGenerator.Core.Tests;

public class LogoBorderTests
{
    private static readonly QrSymbol Symbol = QrSymbol.TryEncode($"https://example.com/{new string('a', 60)}", ErrorCorrection.H)!;

    [Fact]
    public void WithoutBorderNoModuleIsCleared()
    {
        LogoArea area = LogoArea.For(Symbol, 20);

        QrSymbol drawn = LogoBorder.Draw(Symbol, area, Opaque(area.Size, (_, _) => true), 0).Symbol;

        Assert.Same(Symbol, drawn);
    }

    [Fact]
    public void ASquareLogoGetsAFrameOfOneModule()
    {
        LogoArea area = LogoArea.For(Symbol, 20);

        bool[,] cleared = LogoBorder.ClearedModules(Symbol, area, Opaque(area.Size, (_, _) => true), 1);

        for (int row = 0; row < Symbol.Size; row++)
        {
            for (int column = 0; column < Symbol.Size; column++)
            {
                bool isInFrame = column >= area.Start - 1 && column <= area.Start + area.Size
                    && row >= area.Start - 1 && row <= area.Start + area.Size;
                bool expected = isInFrame && !FunctionPatterns.Contains(Symbol, column, row);

                Assert.True(expected == cleared[row, column], $"Module {column}, {row}");
            }
        }
    }

    [Theory]
    [InlineData(1, 9)]
    // 5 × 5 modules without the 4 corners: a step of a circle.
    [InlineData(2, 21)]
    public void ASingleCoveredModuleGetsARoundBorder(int width, int expectedCount)
    {
        LogoArea area = FreeModule();

        bool[,] cleared = LogoBorder.ClearedModules(Symbol, area, [255], width);

        Assert.Equal(expectedCount, cleared.Cast<bool>().Count(isCleared => isCleared));
        Assert.True(cleared[area.Start + width, area.Start]);
        Assert.Equal(width == 1, cleared[area.Start + width, area.Start + width]);
    }

    [Fact]
    public void AFaintPartOfTheLogoDoesNotCount()
    {
        LogoArea area = FreeModule();

        bool[,] faint = LogoBorder.ClearedModules(Symbol, area, [LogoBorder.CoveringOpacity - 1], 1);
        bool[,] covering = LogoBorder.ClearedModules(Symbol, area, [LogoBorder.CoveringOpacity], 1);

        Assert.DoesNotContain(true, faint.Cast<bool>());
        Assert.Contains(true, covering.Cast<bool>());
    }

    [Fact]
    public void AMeasurementOfTheWrongSizeClearsNothing()
    {
        LogoArea area = LogoArea.For(Symbol, 20);

        bool[,] cleared = LogoBorder.ClearedModules(Symbol, area, new byte[area.Size * area.Size + 1], 1);

        Assert.DoesNotContain(true, cleared.Cast<bool>());
    }

    [Fact]
    public void TheFunctionPatternsAreNeverCleared()
    {
        // A border as wide as the whole symbol would clear everything else.
        var area = new LogoArea(0, Symbol.Size);
        bool[,] cleared = LogoBorder.ClearedModules(Symbol, area, Opaque(area.Size, (_, _) => true), 2);

        for (int row = 0; row < Symbol.Size; row++)
        {
            for (int column = 0; column < Symbol.Size; column++)
            {
                Assert.True(cleared[row, column] != FunctionPatterns.Contains(Symbol, column, row), $"Module {column}, {row}");
            }
        }
    }

    [Fact]
    public void ClearedModulesAreLightAndTheOthersStay()
    {
        LogoArea area = LogoArea.For(Symbol, 25);
        byte[] opacity = Opaque(area.Size, Disk(area.Size));
        bool[,] cleared = LogoBorder.ClearedModules(Symbol, area, opacity, 2);

        QrSymbol drawn = LogoBorder.Draw(Symbol, area, opacity, 2).Symbol;

        Assert.Equal(Symbol.Version, drawn.Version);
        Assert.Equal(Symbol.ErrorCorrection, drawn.ErrorCorrection);

        for (int row = 0; row < Symbol.Size; row++)
        {
            for (int column = 0; column < Symbol.Size; column++)
            {
                Assert.Equal(Symbol.IsDark(column, row) && !cleared[row, column], drawn.IsDark(column, row));
            }
        }
    }

    /// <summary>
    /// The worst case: a logo that covers its whole area, or a round one, drawn dark, with each border around it.
    /// The scanner restores both the covered and the cleared modules.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(12)]
    [InlineData(16)]
    [InlineData(22)]
    [InlineData(30)]
    [InlineData(40)]
    public void ACodeWithADarkLogoAndItsBorderIsStillRead(int version)
    {
        (QrSymbol symbol, string text) = SymbolOfVersion(version);

        foreach (int sizePercent in QrSettings.LogoSizes)
        {
            LogoArea area = LogoArea.For(symbol, sizePercent);

            foreach (Func<int, int, bool> shape in new[] { (_, _) => true, Disk(area.Size) })
            {
                byte[] opacity = Opaque(area.Size, shape);

                foreach (int width in LogoBorder.Widths)
                {
                    QrSymbol drawn = LogoBorder.Draw(symbol, area, opacity, width).Symbol;
                    bool IsCovered(int column, int row) => area.Contains(column, row) && shape(column - area.Start, row - area.Start);

                    Assert.True(text == QrReader.TryRead(drawn, IsCovered), $"Version {symbol.Version}, {sizePercent} %, border {width}");
                }
            }
        }
    }

    [Fact]
    public void TheBorderGetsNarrowerIfTheLogoWouldHideTooMuch()
    {
        (QrSymbol symbol, _) = SymbolOfVersion(5);
        LogoArea largest = LogoArea.For(symbol, QrSettings.LogoSizes.Max());
        LogoArea small = LogoArea.For(symbol, QrSettings.LogoSizes.Min());

        Assert.Equal(0, LogoBorder.Draw(symbol, largest, Opaque(largest.Size, (_, _) => true), 2).Width);
        Assert.Equal(2, LogoBorder.Draw(symbol, small, Opaque(small.Size, (_, _) => true), 2).Width);
    }

    /// <summary>
    /// The longest text that still fits into the version with level H, so the code is as full as it can be.
    /// </summary>
    private static (QrSymbol Symbol, string Text) SymbolOfVersion(int version)
    {
        static string Text(int length) => new string('a', length);

        int low = 1;
        int high = 4000;

        while (low < high)
        {
            int middle = (low + high) / 2;
            QrSymbol? symbol = QrSymbol.TryEncode(Text(middle), ErrorCorrection.H);

            if (symbol is null || symbol.Version > version)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        // The first length that does not fit anymore.
        QrSymbol found = QrSymbol.TryEncode(Text(low - 1), ErrorCorrection.H)!;
        Assert.Equal(version, found.Version);
        return (found, Text(low - 1));
    }

    /// <summary>
    /// An area of one module in the middle of the symbol, at least 2 modules away from all function patterns.
    /// </summary>
    private static LogoArea FreeModule()
    {
        for (int start = Symbol.Size / 2; start < Symbol.Size; start++)
        {
            bool isFree = Enumerable.Range(-2, 5).All(dy => Enumerable.Range(-2, 5).All(dx => !FunctionPatterns.Contains(Symbol, start + dx, start + dy)));

            if (isFree)
            {
                return new LogoArea(start, 1);
            }
        }

        throw new InvalidOperationException("No free module.");
    }

    /// <summary>
    /// The measurement of the browser for a logo that is opaque where the shape says so.
    /// </summary>
    private static byte[] Opaque(int size, Func<int, int, bool> shape)
    {
        var opacity = new byte[size * size];

        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                opacity[row * size + column] = shape(column, row) ? (byte)255 : (byte)0;
            }
        }

        return opacity;
    }

    /// <summary>
    /// A round logo that fills its square: the modules whose middle lies inside the circle.
    /// </summary>
    private static Func<int, int, bool> Disk(int size)
    {
        double radius = size / 2.0;
        return (column, row) => Math.Pow(column + 0.5 - radius, 2) + Math.Pow(row + 0.5 - radius, 2) <= radius * radius;
    }
}
