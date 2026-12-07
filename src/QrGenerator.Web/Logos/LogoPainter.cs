using Microsoft.JSInterop;

namespace QrGenerator.Web.Logos;

/// <summary>
/// Draws the logo into a PNG through the functions in wwwroot/js/qr-generator.js.
/// C# cannot decode images in WebAssembly, so the browser does this on a canvas.
/// </summary>
public sealed class LogoPainter
{
    public const string PngFunction = "qrGenerator.pngWithLogo";
    public const string GrayFunction = "qrGenerator.grayWithLogo";

    private readonly IJSRuntime javaScript;

    public LogoPainter(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    public async Task<byte[]> PngWithLogoAsync(byte[] png, LogoBox logo)
    {
        using var stream = new MemoryStream(png, writable: false);
        using var streamReference = new DotNetStreamReference(stream);

        return await javaScript.InvokeAsync<byte[]>(PngFunction, streamReference, logo);
    }

    /// <summary>
    /// The PNG with the logo as gray values, one byte per pixel, on the given background.
    /// Returns null if the browser cannot draw the image.
    /// </summary>
    public async Task<byte[]?> GrayWithLogoAsync(byte[] png, LogoBox logo, RgbColor background)
    {
        using var stream = new MemoryStream(png, writable: false);
        using var streamReference = new DotNetStreamReference(stream);

        try
        {
            return await javaScript.InvokeAsync<byte[]?>(GrayFunction, streamReference, logo, background.ToHex());
        }
        catch (JSException)
        {
            return null;
        }
    }
}
