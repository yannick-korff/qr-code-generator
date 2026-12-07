namespace QrGenerator.Core;

/// <summary>
/// Everything that decides how the code looks, apart from its content.
/// </summary>
public sealed class QrSettings
{
    public const int DefaultQuietZone = 4;
    public const int MaximumQuietZone = 20;

    public const int MinimumPrintWidth = 10;
    public const int MaximumPrintWidth = 1000;

    /// <summary>
    /// Below this contrast ratio, the app warns that scanners may fail. It is a rule of thumb, not a limit of the standard.
    /// </summary>
    public const double MinimumContrast = 4.0;

    public static readonly IReadOnlyList<int> PngWidths = [256, 512, 1024, 2048];

    /// <summary>
    /// The widths of the logo as a share of the code. Up to 35 %, error correction H restores the covered modules
    /// even under a completely dark logo. At 40 %, some versions can no longer be read.
    /// </summary>
    public static readonly IReadOnlyList<int> LogoSizes = [10, 15, 20, 25, 30, 35];

    private int quietZone = DefaultQuietZone;
    private int printWidth = 40;
    private int pngWidth = 1024;
    private int logoSize = 20;
    private int logoBorder = 1;

    /// <summary>
    /// The lowest error correction. With <see cref="RaiseErrorCorrection"/>, the code can get a higher one.
    /// </summary>
    public ErrorCorrection ErrorCorrection { get; set; } = ErrorCorrection.M;

    /// <summary>
    /// Uses the highest error correction that fits into the same size of the code.
    /// </summary>
    public bool RaiseErrorCorrection { get; set; } = true;

    /// <summary>
    /// The empty border around the code, in modules. The standard asks for 4 modules.
    /// A value outside 0 to <see cref="MaximumQuietZone"/> is set to the nearest limit.
    /// </summary>
    public int QuietZone
    {
        get => quietZone;
        set => quietZone = Math.Clamp(value, 0, MaximumQuietZone);
    }

    public RgbColor Foreground { get; set; } = RgbColor.Black;

    /// <summary>
    /// The background of the code. With a transparent background, it is the color of the surface the code is placed on.
    /// It is then only used for the preview and the contrast check.
    /// </summary>
    public RgbColor Background { get; set; } = RgbColor.White;

    public bool TransparentBackground { get; set; }

    /// <summary>
    /// The wanted width of the PNG file in pixels, one of <see cref="PngWidths"/>. The real width can be a little smaller,
    /// because every module gets the same whole number of pixels. Another value is set to the nearest of the widths.
    /// </summary>
    public int PngWidth
    {
        get => pngWidth;
        set => pngWidth = PngWidths.MinBy(width => Math.Abs(width - value));
    }

    /// <summary>
    /// The width of the printed code in millimeters, including the quiet zone. It is stored in the SVG and in the PNG,
    /// so that both are printed at this size. A value outside the limits is set to the nearest limit.
    /// </summary>
    public int PrintWidth
    {
        get => printWidth;
        set => printWidth = Math.Clamp(value, MinimumPrintWidth, MaximumPrintWidth);
    }

    /// <summary>
    /// The width of the logo in percent of the code, one of <see cref="LogoSizes"/>.
    /// Another value is set to the nearest of the sizes.
    /// </summary>
    public int LogoSize
    {
        get => logoSize;
        set => logoSize = LogoSizes.MinBy(size => Math.Abs(size - value));
    }

    /// <summary>
    /// The width of the light border around the shape of the logo in modules, one of <see cref="Core.LogoBorder.Widths"/>.
    /// 0 keeps all modules. Another value is set to the nearest of the widths.
    /// </summary>
    public int LogoBorder
    {
        get => logoBorder;
        set => logoBorder = Core.LogoBorder.Widths.MinBy(width => Math.Abs(width - value));
    }

    public ColorWarning CheckColors()
    {
        if (RgbColor.ContrastRatio(Foreground, Background) < MinimumContrast)
        {
            return ColorWarning.LowContrast;
        }

        if (Foreground.RelativeLuminance > Background.RelativeLuminance)
        {
            return ColorWarning.Inverted;
        }

        return ColorWarning.None;
    }
}
