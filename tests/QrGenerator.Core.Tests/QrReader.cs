using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace QrGenerator.Core.Tests;

/// <summary>
/// Reads a code with ZXing, the library behind many scanner apps. No character set is given,
/// so ZXing has to find out the encoding itself, as a phone does.
/// </summary>
public static class QrReader
{
    private const int PixelsPerModule = 4;
    private const int QuietZone = 4;

    public static string Read(QrSymbol symbol)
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
                luminances[y * width + x] = isInside && symbol.IsDark(column, row) ? (byte)0 : (byte)255;
            }
        }

        return Read(luminances, width, width);
    }

    /// <summary>
    /// Reads a gray image with one byte per pixel, 0 for black and 255 for white.
    /// </summary>
    public static string Read(byte[] luminances, int width, int height)
    {
        var source = new RGBLuminanceSource(luminances, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
        var image = new BinaryBitmap(new HybridBinarizer(source));
        Result? result = new QRCodeReader().decode(image);

        Assert.NotNull(result);
        return result.Text;
    }
}
