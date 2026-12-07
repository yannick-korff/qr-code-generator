using System.Diagnostics;
using QRCoder;
using QRCoder.Exceptions;

namespace QrGenerator.Core;

/// <summary>
/// The modules of a QR code, without the quiet zone. QRCoder calculates them, everything else is done by this app.
/// </summary>
/// <remarks>
/// QRCoder also offers renderers for SVG and PNG, but they only know a quiet zone of 4 modules or none.
/// That is why the app only takes the modules from QRCoder and draws the files itself.
/// </remarks>
public sealed class QrSymbol
{
    /// <summary>
    /// QRCoder always adds a quiet zone of 4 modules. It is removed here,
    /// because the app draws its own quiet zone with the chosen width.
    /// </summary>
    private const int QuietZoneOfQrCoder = 4;

    private const int SmallestVersionThatFits = -1;

    private readonly bool[,] darkModules;

    private QrSymbol(int version, ErrorCorrection errorCorrection, bool[,] darkModules)
    {
        Version = version;
        ErrorCorrection = errorCorrection;
        this.darkModules = darkModules;
    }

    /// <summary>
    /// The version from 1 to 40, which sets the number of modules: version 1 has 21 × 21, every further version 4 more per side.
    /// </summary>
    public int Version { get; }

    /// <summary>
    /// The error correction that is really used. It can be higher than the chosen one,
    /// see <see cref="TryEncodeWithHighestErrorCorrection"/>.
    /// </summary>
    public ErrorCorrection ErrorCorrection { get; }

    /// <summary>
    /// The number of modules per side.
    /// </summary>
    public int Size => darkModules.GetLength(0);

    public bool IsDark(int column, int row) => darkModules[row, column];

    /// <summary>
    /// The same code in which the given modules are light. The version and the error correction stay,
    /// as the scanner restores the cleared modules through the error correction. Used for the border around a logo.
    /// </summary>
    public QrSymbol WithLightModules(Func<int, int, bool> isLight)
    {
        var modules = new bool[Size, Size];

        for (int row = 0; row < Size; row++)
        {
            for (int column = 0; column < Size; column++)
            {
                modules[row, column] = darkModules[row, column] && !isLight(column, row);
            }
        }

        return new QrSymbol(Version, ErrorCorrection, modules);
    }

    /// <summary>
    /// Encodes the text with the smallest version that fits. Returns null if the text is too long for a QR code.
    /// </summary>
    public static QrSymbol? TryEncode(string text, ErrorCorrection errorCorrection)
    {
        return TryEncode(text, errorCorrection, SmallestVersionThatFits);
    }

    /// <summary>
    /// Encodes the text with at least the given error correction. If a higher error correction fits into the same version,
    /// the highest of them is used. The code keeps its size, but can still be read with more damage.
    /// </summary>
    /// <remarks>
    /// The levels are tried from H downwards, so the first one that fits is the best. A level that does not fit
    /// costs little, because QRCoder checks the length before it places the modules. With 2000 bytes, it took
    /// about 1 ms instead of about 56 ms for a full calculation (measured in .NET on the desktop).
    /// So raising costs at most one additional calculation.
    /// </remarks>
    public static QrSymbol? TryEncodeWithHighestErrorCorrection(string text, ErrorCorrection minimum)
    {
        QrSymbol? smallest = TryEncode(text, minimum, SmallestVersionThatFits);

        if (smallest is null)
        {
            return null;
        }

        for (ErrorCorrection level = ErrorCorrection.H; level > minimum; level--)
        {
            QrSymbol? sameSize = TryEncode(text, level, smallest.Version);

            if (sameSize is not null)
            {
                return sameSize;
            }
        }

        return smallest;
    }

    /// <remarks>
    /// The text is always stored as UTF-8. Without this, QRCoder would use ISO-8859-1 for texts like "Grüße",
    /// and some scanners would show wrong characters.
    /// </remarks>
    private static QrSymbol? TryEncode(string text, ErrorCorrection errorCorrection, int version)
    {
        QRCodeData data;

        try
        {
            data = QRCodeGenerator.GenerateQrCode(text, ToEccLevel(errorCorrection), forceUtf8: true, requestedVersion: version);
        }
        catch (DataTooLongException)
        {
            return null;
        }

        using (data)
        {
            int size = data.ModuleMatrix.Count - 2 * QuietZoneOfQrCoder;
            var darkModules = new bool[size, size];

            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    darkModules[row, column] = data.ModuleMatrix[row + QuietZoneOfQrCoder][column + QuietZoneOfQrCoder];
                }
            }

            return new QrSymbol(data.Version, errorCorrection, darkModules);
        }
    }

    private static QRCodeGenerator.ECCLevel ToEccLevel(ErrorCorrection errorCorrection) => errorCorrection switch
    {
        ErrorCorrection.L => QRCodeGenerator.ECCLevel.L,
        ErrorCorrection.M => QRCodeGenerator.ECCLevel.M,
        ErrorCorrection.Q => QRCodeGenerator.ECCLevel.Q,
        ErrorCorrection.H => QRCodeGenerator.ECCLevel.H,
        _ => throw new UnreachableException(),
    };
}
