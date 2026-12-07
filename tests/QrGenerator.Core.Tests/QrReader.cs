namespace QrGenerator.Core.Tests;

/// <summary>
/// Reads a code with the <see cref="CodeReader"/> of the app and fails the test if nothing can be read.
/// </summary>
public static class QrReader
{
    private const int PixelsPerModule = 4;
    private const int QuietZone = 4;

    public static string Read(QrSymbol symbol)
    {
        return Read(symbol, coveredArea: null);
    }

    /// <summary>
    /// Reads the code with all modules of the covered area drawn dark, which is the worst case for a logo.
    /// </summary>
    public static string Read(QrSymbol symbol, LogoArea? coveredArea)
    {
        int width = (symbol.Size + 2 * QuietZone) * PixelsPerModule;
        var luminances = new byte[width * width];

        for (int y = 0; y < width; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int column = x / PixelsPerModule - QuietZone;
                int row = y / PixelsPerModule - QuietZone;
                bool isInside = column >= 0 && row >= 0 && column < symbol.Size && row < symbol.Size;
                bool isCovered = coveredArea is LogoArea area && area.Contains(column, row);
                bool isDark = isInside && (isCovered || symbol.IsDark(column, row));
                luminances[y * width + x] = isDark ? (byte)0 : (byte)255;
            }
        }

        return Read(luminances, width, width);
    }

    /// <summary>
    /// Reads the code with the covered modules drawn dark. Returns null if nothing can be read.
    /// </summary>
    public static string? TryRead(QrSymbol symbol, Func<int, int, bool> isCovered)
    {
        int width = (symbol.Size + 2 * QuietZone) * PixelsPerModule;
        var luminances = new byte[width * width];

        for (int y = 0; y < width; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int column = x / PixelsPerModule - QuietZone;
                int row = y / PixelsPerModule - QuietZone;
                bool isInside = column >= 0 && row >= 0 && column < symbol.Size && row < symbol.Size;
                bool isDark = isInside && (isCovered(column, row) || symbol.IsDark(column, row));
                luminances[y * width + x] = isDark ? (byte)0 : (byte)255;
            }
        }

        return CodeReader.TryRead(luminances, width, width);
    }

    /// <summary>
    /// Reads a gray image with one byte per pixel, 0 for black and 255 for white.
    /// </summary>
    public static string Read(byte[] luminances, int width, int height)
    {
        string? text = CodeReader.TryRead(luminances, width, height);

        Assert.NotNull(text);
        return text;
    }
}
