namespace QrGenerator.Core;

/// <summary>
/// The square in the middle of the code that the logo covers, in modules of the symbol without quiet zone.
/// </summary>
/// <remarks>
/// The modules under the logo stay. Transparent parts of the logo show them, so a round or free-form logo needs no
/// special area. Whoever wants a free border around the logo gives the logo an opaque background with a margin.
/// The scanner restores the covered modules through the error correction, so the code is always encoded with level H.
/// The area never touches the parts that a scanner needs to find and read the code: the three finder patterns,
/// the timing patterns and the format information. They all lie within 9 modules of the edges.
/// </remarks>
public readonly record struct LogoArea(int Start, int Size)
{
    private const int ReservedBorder = 9;

    /// <param name="sizePercent">The width of the area as a share of the width of the symbol.</param>
    public static LogoArea For(QrSymbol symbol, int sizePercent)
    {
        int size = (int)Math.Round(symbol.Size * sizePercent / 100.0);
        size = Math.Min(size, symbol.Size - 2 * ReservedBorder);

        // A symbol has an odd number of modules. With an odd size too, the area lies exactly in the middle.
        if ((symbol.Size - size) % 2 != 0)
        {
            size++;
        }

        return new LogoArea((symbol.Size - size) / 2, size);
    }

    public bool Contains(int column, int row)
    {
        return column >= Start && column < Start + Size && row >= Start && row < Start + Size;
    }
}
