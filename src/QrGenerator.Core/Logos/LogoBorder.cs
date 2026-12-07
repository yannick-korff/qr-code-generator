namespace QrGenerator.Core;

/// <summary>
/// A light border that follows the shape of the logo. Every module that the logo covers, and every module within
/// the width of the border around it, is drawn light. A round logo thus gets a round border, a square one a square border.
/// </summary>
/// <remarks>
/// Only whole modules are cleared, so the scanner still sees a clean grid. The modules that a scanner needs to find
/// and read the code are never cleared, see <see cref="FunctionPatterns"/>. The cleared modules are restored through
/// the error correction like the ones under the logo, so the border costs some of its reserve.
/// The browser measures where the logo covers the modules, because C# cannot decode images in WebAssembly.
/// </remarks>
public static class LogoBorder
{
    /// <summary>
    /// The widths of the border in modules. 0 keeps all modules, transparent parts of the logo then show them.
    /// </summary>
    public static readonly IReadOnlyList<int> Widths = [0, 1, 2];

    /// <summary>
    /// A module counts as covered if a pixel of the logo over it has at least this opacity, from 0 to 255.
    /// A soft shadow or the smoothed edge of a shape alone does not count.
    /// </summary>
    public const byte CoveringOpacity = 128;

    /// <summary>
    /// The symbol with the light border around the logo and the width of the border that was drawn. This is the widest
    /// border up to the wanted width for which the logo and its border hide no more modules than the largest logo square,
    /// <see cref="QrSettings.LogoSizes"/>. Up to that, error correction H restores the code even under a completely
    /// dark logo. A round logo hides fewer modules than its square, so it can keep a wider border.
    /// </summary>
    /// <param name="opacity">The highest opacity of the logo over each module of the area, row by row,
    /// area.Size × area.Size values. With another length, no module is cleared.</param>
    /// <param name="wantedWidth">The wanted width of the border in modules, one of <see cref="Widths"/>.</param>
    public static (QrSymbol Symbol, int Width) Draw(QrSymbol symbol, LogoArea area, byte[] opacity, int wantedWidth)
    {
        if (opacity.Length != area.Size * area.Size)
        {
            return (symbol, 0);
        }

        LogoArea largest = LogoArea.For(symbol, QrSettings.LogoSizes.Max());
        int allowedModules = largest.Size * largest.Size;

        for (int width = wantedWidth; width > 0; width--)
        {
            bool[,] cleared = ClearedModules(symbol, area, opacity, width);

            if (HiddenModules(symbol, area, opacity, cleared) <= allowedModules)
            {
                return (symbol.WithLightModules((column, row) => cleared[row, column]), width);
            }
        }

        return (symbol, 0);
    }

    /// <summary>
    /// The modules that are drawn light, as [row, column] of the symbol: the ones the logo covers and the ones
    /// within the width around them. The width is taken as it is, see <see cref="Draw"/>.
    /// </summary>
    /// <param name="opacity">The highest opacity of the logo over each module of the area, row by row,
    /// area.Size × area.Size values. With another length, no module is cleared.</param>
    /// <param name="width">The width of the border in modules.</param>
    public static bool[,] ClearedModules(QrSymbol symbol, LogoArea area, byte[] opacity, int width)
    {
        var cleared = new bool[symbol.Size, symbol.Size];

        if (width <= 0 || opacity.Length != area.Size * area.Size)
        {
            return cleared;
        }

        // A round neighborhood: with a width of 1, the 8 neighbors; with 2, a 5 × 5 square without its corners.
        // The extra "+ width" gives the same steps as a circle through the middle of the modules on the edge.
        int squaredReach = width * width + width;

        for (int areaRow = 0; areaRow < area.Size; areaRow++)
        {
            for (int areaColumn = 0; areaColumn < area.Size; areaColumn++)
            {
                if (opacity[areaRow * area.Size + areaColumn] < CoveringOpacity)
                {
                    continue;
                }

                for (int dy = -width; dy <= width; dy++)
                {
                    for (int dx = -width; dx <= width; dx++)
                    {
                        int row = area.Start + areaRow + dy;
                        int column = area.Start + areaColumn + dx;
                        bool isInside = row >= 0 && column >= 0 && row < symbol.Size && column < symbol.Size;

                        if (isInside && dx * dx + dy * dy <= squaredReach && !FunctionPatterns.Contains(symbol, column, row))
                        {
                            cleared[row, column] = true;
                        }
                    }
                }
            }
        }

        return cleared;
    }

    /// <summary>
    /// The modules that the scanner cannot see as they are: the cleared ones and all that the logo touches at all.
    /// </summary>
    private static int HiddenModules(QrSymbol symbol, LogoArea area, byte[] opacity, bool[,] cleared)
    {
        int count = 0;

        for (int row = 0; row < symbol.Size; row++)
        {
            for (int column = 0; column < symbol.Size; column++)
            {
                bool isTouched = area.Contains(column, row) && opacity[(row - area.Start) * area.Size + column - area.Start] > 0;

                if (cleared[row, column] || isTouched)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
