using Microsoft.JSInterop;
using QrGenerator.Web.Logos;

namespace QrGenerator.Web.Sharing;

/// <summary>
/// Copies a text or a PNG image to the clipboard through the functions in wwwroot/js/qr-generator.js.
/// </summary>
/// <remarks>
/// Both methods return false if the browser does not allow the access, for example on a page without HTTPS
/// or in an older browser without images in the clipboard.
/// </remarks>
public sealed class ClipboardWriter
{
    public const string TextScriptFunction = "qrGenerator.copyText";
    public const string ImageScriptFunction = "qrGenerator.copyPng";

    private readonly IJSRuntime javaScript;

    public ClipboardWriter(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    public async Task<bool> CopyTextAsync(string text)
    {
        return await javaScript.InvokeAsync<bool>(TextScriptFunction, text);
    }

    /// <param name="logo">The logo that the script draws into the PNG, or null for a code without logo.</param>
    public async Task<bool> CopyPngAsync(byte[] png, LogoBox? logo)
    {
        using var stream = new MemoryStream(png, writable: false);
        using var streamReference = new DotNetStreamReference(stream);

        return await javaScript.InvokeAsync<bool>(ImageScriptFunction, streamReference, logo);
    }
}
