using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// Draws the code as an SVG file. One unit of the SVG is one module, so the file stays sharp at every size.
/// </summary>
public static class SvgWriter
{
    /// <summary>
    /// The width and height are given in millimeters, so the file is printed at the chosen print width.
    /// A logo is drawn over the modules of the <see cref="LogoArea"/>.
    /// </summary>
    public static string Write(QrSymbol symbol, QrSettings settings, QrLogo? logo = null)
    {
        int size = symbol.Size + 2 * settings.QuietZone;
        string printSize = $"{settings.PrintWidth}mm";

        var svg = new StringBuilder();
        svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {size} {size}\" width=\"{printSize}\" height=\"{printSize}\" shape-rendering=\"crispEdges\">");

        if (!settings.TransparentBackground)
        {
            svg.Append($"<rect width=\"{size}\" height=\"{size}\" fill=\"{settings.Background.ToHex()}\"/>");
        }

        svg.Append($"<path fill=\"{settings.Foreground.ToHex()}\" d=\"{DarkModulesAsPath(symbol, settings.QuietZone)}\"/>");

        if (logo is not null)
        {
            LogoArea area = LogoArea.For(symbol, settings.LogoSize);
            int start = area.Start + settings.QuietZone;
            svg.Append($"<image href=\"{logo.DataUri}\" x=\"{start}\" y=\"{start}\" width=\"{area.Size}\" height=\"{area.Size}\" preserveAspectRatio=\"xMidYMid meet\"/>");
        }

        svg.Append("</svg>");
        return svg.ToString();
    }

    /// <summary>
    /// Neighboring dark modules of a row are drawn as one rectangle, which keeps the file small.
    /// A run of three modules at x = 5, y = 7 becomes "M5 7h3v1h-3z".
    /// </summary>
    private static string DarkModulesAsPath(QrSymbol symbol, int quietZone)
    {
        var path = new StringBuilder();

        for (int row = 0; row < symbol.Size; row++)
        {
            int column = 0;

            while (column < symbol.Size)
            {
                if (!symbol.IsDark(column, row))
                {
                    column++;
                    continue;
                }

                int runStart = column;

                while (column < symbol.Size && symbol.IsDark(column, row))
                {
                    column++;
                }

                int runLength = column - runStart;
                path.Append($"M{runStart + quietZone} {row + quietZone}h{runLength}v1h-{runLength}z");
            }
        }

        return path.ToString();
    }
}
