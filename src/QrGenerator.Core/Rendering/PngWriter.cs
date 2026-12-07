using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// Draws the code as a PNG file with two colors.
/// </summary>
/// <remarks>
/// Every pixel is stored as a single bit that points into a palette of the two colors.
/// A code of 2048 × 2048 pixels thus needs only 512 KB before compression, instead of 12 MB with full colors.
/// </remarks>
public static class PngWriter
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    private const double MillimetersPerMeter = 1000;
    private const double MillimetersPerInch = 25.4;
    private const byte UnitMeter = 1;
    private const byte FullyTransparent = 0;

    private const byte BitDepth = 1;
    private const byte ColorTypePalette = 3;
    private const byte FilterNone = 0;

    /// <summary>
    /// The number of pixels per module, so that the image is at most as wide as wanted. At least 1.
    /// </summary>
    public static int PixelsPerModule(QrSymbol symbol, QrSettings settings)
    {
        int modules = symbol.Size + 2 * settings.QuietZone;
        return Math.Max(1, settings.PngWidth / modules);
    }

    public static int ImageWidth(QrSymbol symbol, QrSettings settings)
    {
        return (symbol.Size + 2 * settings.QuietZone) * PixelsPerModule(symbol, settings);
    }

    /// <summary>
    /// The resolution at which the image has the chosen print width.
    /// </summary>
    public static int DotsPerInch(QrSymbol symbol, QrSettings settings)
    {
        return (int)Math.Round(ImageWidth(symbol, settings) * MillimetersPerInch / settings.PrintWidth);
    }

    /// <param name="pixelsPerModule">A fixed size of the modules instead of the PNG width from the settings,
    /// for the check whether the code can be read back.</param>
    public static byte[] Write(QrSymbol symbol, QrSettings settings, int? pixelsPerModule = null)
    {
        int modulePixels = pixelsPerModule ?? PixelsPerModule(symbol, settings);
        int width = (symbol.Size + 2 * settings.QuietZone) * modulePixels;

        using var file = new MemoryStream();
        file.Write(Signature);
        WriteChunk(file, "IHDR", Header(width));
        WriteChunk(file, "PLTE", Palette(settings));

        if (settings.TransparentBackground)
        {
            // Holds the opacity of the palette colors. Only the first one, the background, is given,
            // the modules keep the full opacity.
            WriteChunk(file, "tRNS", [FullyTransparent]);
        }

        WriteChunk(file, "pHYs", PhysicalSize(width, settings.PrintWidth));
        WriteChunk(file, "IDAT", Compress(Pixels(symbol, settings.QuietZone, modulePixels, width)));
        WriteChunk(file, "IEND", []);
        return file.ToArray();
    }

    /// <summary>
    /// Sets the resolution of a PNG from another source, so it is printed at the print width as well.
    /// The browser writes the PNG with a logo without this information.
    /// </summary>
    public static byte[] SetPrintWidth(byte[] png, int printWidth)
    {
        int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(Signature.Length + 8));

        using var file = new MemoryStream();
        file.Write(Signature);
        int position = Signature.Length;

        while (position < png.Length)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position));
            string type = Encoding.ASCII.GetString(png, position + 4, 4);
            int chunkEnd = position + 12 + length;

            if (type != "pHYs")
            {
                file.Write(png.AsSpan(position, chunkEnd - position));
            }

            // The new resolution follows the header, as PNG requires it before the image data.
            if (type == "IHDR")
            {
                WriteChunk(file, "pHYs", PhysicalSize(width, printWidth));
            }

            position = chunkEnd;
        }

        return file.ToArray();
    }

    private static byte[] Header(int width)
    {
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0), width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), width);
        header[8] = BitDepth;
        header[9] = ColorTypePalette;
        // Bytes 10 to 12 stay 0: the standard compression, the standard filter method and no interlacing.
        return header;
    }

    /// <summary>
    /// The resolution in pixels per meter, so that programs print the image at the chosen print width.
    /// </summary>
    private static byte[] PhysicalSize(int width, int printWidth)
    {
        int pixelsPerMeter = (int)Math.Round(width * MillimetersPerMeter / printWidth);

        var physicalSize = new byte[9];
        BinaryPrimitives.WriteInt32BigEndian(physicalSize.AsSpan(0), pixelsPerMeter);
        BinaryPrimitives.WriteInt32BigEndian(physicalSize.AsSpan(4), pixelsPerMeter);
        physicalSize[8] = UnitMeter;
        return physicalSize;
    }

    private static byte[] Palette(QrSettings settings)
    {
        RgbColor background = settings.Background;
        RgbColor foreground = settings.Foreground;
        return [background.Red, background.Green, background.Blue, foreground.Red, foreground.Green, foreground.Blue];
    }

    /// <summary>
    /// The rows of the image. Each row starts with its filter byte, followed by one bit per pixel:
    /// 0 for the background, which is the first color of the palette, and 1 for the modules.
    /// The leftmost pixel is the highest bit.
    /// </summary>
    /// <remarks>
    /// All pixel rows of one module row are equal. So each module row is calculated once and then copied.
    /// Calculating every pixel on its own took about 3 seconds for 2048 px in WebAssembly.
    /// </remarks>
    private static byte[] Pixels(QrSymbol symbol, int quietZone, int pixelsPerModule, int width)
    {
        int modules = symbol.Size + 2 * quietZone;
        int bytesPerRow = 1 + (width + 7) / 8;
        var pixels = new byte[bytesPerRow * width];

        for (int moduleRow = 0; moduleRow < modules; moduleRow++)
        {
            byte[] row = PixelRow(symbol, quietZone, moduleRow, pixelsPerModule, bytesPerRow);

            for (int copy = 0; copy < pixelsPerModule; copy++)
            {
                int y = moduleRow * pixelsPerModule + copy;
                row.CopyTo(pixels, y * bytesPerRow);
            }
        }

        return pixels;
    }

    private static byte[] PixelRow(QrSymbol symbol, int quietZone, int moduleRow, int pixelsPerModule, int bytesPerRow)
    {
        var row = new byte[bytesPerRow];
        row[0] = FilterNone;
        int modules = symbol.Size + 2 * quietZone;

        for (int moduleColumn = 0; moduleColumn < modules; moduleColumn++)
        {
            if (!IsDarkModule(symbol, quietZone, moduleColumn, moduleRow))
            {
                continue;
            }

            int firstX = moduleColumn * pixelsPerModule;

            for (int x = firstX; x < firstX + pixelsPerModule; x++)
            {
                row[1 + x / 8] |= (byte)(0x80 >> (x % 8));
            }
        }

        return row;
    }

    private static bool IsDarkModule(QrSymbol symbol, int quietZone, int moduleColumn, int moduleRow)
    {
        int column = moduleColumn - quietZone;
        int row = moduleRow - quietZone;
        bool isInsideSymbol = column >= 0 && row >= 0 && column < symbol.Size && row < symbol.Size;
        return isInsideSymbol && symbol.IsDark(column, row);
    }

    private static byte[] Compress(byte[] data)
    {
        using var compressed = new MemoryStream();

        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal))
        {
            zlib.Write(data);
        }

        return compressed.ToArray();
    }

    private static void WriteChunk(Stream file, string type, byte[] data)
    {
        byte[] typeAndData = [.. Encoding.ASCII.GetBytes(type), .. data];

        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(typeAndData);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc32.Calculate(typeAndData));
        file.Write(number);
    }
}
