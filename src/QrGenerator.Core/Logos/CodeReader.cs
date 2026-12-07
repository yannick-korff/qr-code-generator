using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace QrGenerator.Core;

/// <summary>
/// Reads a code from an image with ZXing, the library behind many scanner apps.
/// It checks whether a code with a logo can still be read.
/// </summary>
/// <remarks>
/// No character set is given, so ZXing has to find out the encoding itself, as a phone does.
/// </remarks>
public static class CodeReader
{
    /// <summary>
    /// Reads a gray image with one byte per pixel, 0 for black and 255 for white.
    /// Returns null if no code can be read.
    /// </summary>
    public static string? TryRead(byte[] luminances, int width, int height)
    {
        var source = new RGBLuminanceSource(luminances, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
        var image = new BinaryBitmap(new HybridBinarizer(source));

        try
        {
            return new QRCodeReader().decode(image)?.Text;
        }
        catch (ReaderException)
        {
            return null;
        }
    }
}
