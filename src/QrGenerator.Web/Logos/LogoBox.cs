namespace QrGenerator.Web.Logos;

/// <summary>
/// Where the script draws the logo into a PNG, in pixels. The names are written in camel case
/// to the script, which reads them as dataUri, x, y and size.
/// </summary>
public sealed record LogoBox(string DataUri, int X, int Y, int Size)
{
    public static LogoBox For(QrLogo logo, LogoArea area, int quietZone, int pixelsPerModule)
    {
        int start = (area.Start + quietZone) * pixelsPerModule;
        return new LogoBox(logo.DataUri, start, start, area.Size * pixelsPerModule);
    }
}
