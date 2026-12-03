using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace QrGenerator.Core.Tests;

/// <summary>
/// Reads the PNG files of <see cref="PngWriter"/> back. It only understands what the writer uses:
/// a palette with 1 bit per pixel and no filter.
/// </summary>
public sealed class PngReader
{
    private PngReader(int width, int height, RgbColor[] palette, byte[] paletteOpacity, int pixelsPerMeter, bool[,] foregroundPixels)
    {
        Width = width;
        Height = height;
        Palette = palette;
        PaletteOpacity = paletteOpacity;
        PixelsPerMeter = pixelsPerMeter;
        this.foregroundPixels = foregroundPixels;
    }

    private readonly bool[,] foregroundPixels;

    public int Width { get; }

    public int Height { get; }

    public RgbColor[] Palette { get; }

    /// <summary>
    /// The opacity of the palette colors from the tRNS chunk. Empty if the image has no such chunk.
    /// </summary>
    public byte[] PaletteOpacity { get; }

    /// <summary>
    /// The resolution from the pHYs chunk, 0 if the image has no such chunk.
    /// </summary>
    public int PixelsPerMeter { get; }

    public bool IsForeground(int x, int y) => foregroundPixels[y, x];

    public static PngReader Read(byte[] file)
    {
        Assert.Equal([137, 80, 78, 71, 13, 10, 26, 10], file[..8]);

        int width = 0;
        int height = 0;
        RgbColor[] palette = [];
        byte[] paletteOpacity = [];
        int pixelsPerMeter = 0;
        using var compressedPixels = new MemoryStream();
        int position = 8;

        while (position < file.Length)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(position));
            string type = Encoding.ASCII.GetString(file, position + 4, 4);
            byte[] data = file[(position + 8)..(position + 8 + length)];

            switch (type)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(4));
                    Assert.Equal(1, data[8]);
                    Assert.Equal(3, data[9]);
                    break;
                case "PLTE":
                    palette = data.Chunk(3).Select(color => new RgbColor(color[0], color[1], color[2])).ToArray();
                    break;
                case "tRNS":
                    paletteOpacity = data;
                    break;
                case "pHYs":
                    pixelsPerMeter = BinaryPrimitives.ReadInt32BigEndian(data);
                    Assert.Equal(pixelsPerMeter, BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(4)));
                    Assert.Equal(1, data[8]);
                    break;
                case "IDAT":
                    compressedPixels.Write(data);
                    break;
            }

            position += 12 + length;
        }

        byte[] rows = Decompress(compressedPixels.ToArray());
        int bytesPerRow = 1 + (width + 7) / 8;
        Assert.Equal(bytesPerRow * height, rows.Length);

        var pixels = new bool[height, width];

        for (int y = 0; y < height; y++)
        {
            Assert.Equal(0, rows[y * bytesPerRow]);

            for (int x = 0; x < width; x++)
            {
                byte packed = rows[y * bytesPerRow + 1 + x / 8];
                pixels[y, x] = (packed & (0x80 >> (x % 8))) != 0;
            }
        }

        return new PngReader(width, height, palette, paletteOpacity, pixelsPerMeter, pixels);
    }

    public string ReadQrCode()
    {
        var luminances = new byte[Width * Height];

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                luminances[y * Width + x] = IsForeground(x, y) ? (byte)0 : (byte)255;
            }
        }

        return QrReader.Read(luminances, Width, Height);
    }

    private static byte[] Decompress(byte[] data)
    {
        using var zlib = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress);
        using var result = new MemoryStream();
        zlib.CopyTo(result);
        return result.ToArray();
    }
}
