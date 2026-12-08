using System.Globalization;

namespace QrGenerator.Core;

/// <summary>
/// A color as it comes from a color field of the browser, written as #rrggbb.
/// </summary>
public readonly record struct RgbColor(byte Red, byte Green, byte Blue)
{
    public static readonly RgbColor Black = new(0, 0, 0);
    public static readonly RgbColor White = new(255, 255, 255);

    /// <summary>
    /// Reads a color like "#1a2b3c". The # may be left out, as it is in a shared link.
    /// The short form of CSS is read as well, "#000" is "#000000", so black is quickly typed on a phone.
    /// </summary>
    public static bool TryParse(string? text, out RgbColor color)
    {
        color = Black;
        string hex = (text ?? "").Trim().TrimStart('#');

        if (hex.Length == 3)
        {
            hex = string.Concat(hex.Select(digit => $"{digit}{digit}"));
        }

        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value))
        {
            return false;
        }

        color = new RgbColor((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    public string ToHex() => $"#{Red:x2}{Green:x2}{Blue:x2}";

    /// <summary>
    /// The brightness as the eye sees it, from 0 for black to 1 for white, as defined in WCAG 2.
    /// </summary>
    public double RelativeLuminance =>
        0.2126 * Linear(Red) + 0.7152 * Linear(Green) + 0.0722 * Linear(Blue);

    /// <summary>
    /// The contrast ratio of WCAG 2, from 1 for equal colors to 21 for black on white.
    /// </summary>
    public static double ContrastRatio(RgbColor first, RgbColor second)
    {
        double lighter = Math.Max(first.RelativeLuminance, second.RelativeLuminance);
        double darker = Math.Min(first.RelativeLuminance, second.RelativeLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Linear(byte channel)
    {
        double value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
