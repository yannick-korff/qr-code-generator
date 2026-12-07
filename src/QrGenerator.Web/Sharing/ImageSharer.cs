using Microsoft.JSInterop;

namespace QrGenerator.Web.Sharing;

/// <summary>
/// Opens the share menu of the system with the PNG, for example to send the code in a chat,
/// through the function sharePng in wwwroot/js/qr-generator.js.
/// </summary>
public sealed class ImageSharer
{
    public const string ScriptFunction = "qrGenerator.sharePng";

    private readonly IJSRuntime javaScript;

    public ImageSharer(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    public async Task<ShareResult> SharePngAsync(string fileName, byte[] png)
    {
        using var stream = new MemoryStream(png, writable: false);
        using var streamReference = new DotNetStreamReference(stream);

        string result = await javaScript.InvokeAsync<string>(ScriptFunction, fileName, streamReference);

        return result switch
        {
            "shared" => ShareResult.Shared,
            "canceled" => ShareResult.Canceled,
            "unsupported" => ShareResult.Unsupported,
            _ => ShareResult.Failed,
        };
    }
}

public enum ShareResult
{
    Shared,

    /// <summary>
    /// The user closed the share menu without choosing an app.
    /// </summary>
    Canceled,

    /// <summary>
    /// The browser cannot share files, for example Firefox on a computer.
    /// </summary>
    Unsupported,

    Failed,
}
