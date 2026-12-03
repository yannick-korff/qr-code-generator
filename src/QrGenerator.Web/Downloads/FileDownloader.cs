using Microsoft.JSInterop;

namespace QrGenerator.Web.Downloads;

/// <summary>
/// Saves a file in the browser. Blazor cannot do this on its own, so the bytes are handed to
/// qrGenerator.downloadFile in wwwroot/js/qr-generator.js, which saves them as a Blob.
/// </summary>
public sealed class FileDownloader
{
    public const string ScriptFunction = "qrGenerator.downloadFile";

    private readonly IJSRuntime javaScript;

    public FileDownloader(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    public async Task DownloadAsync(string fileName, string contentType, byte[] content)
    {
        // A stream reference transfers the bytes in binary form and in parts.
        // A byte array as a normal argument would be limited in size by the interop.
        using var stream = new MemoryStream(content, writable: false);
        using var streamReference = new DotNetStreamReference(stream);

        await javaScript.InvokeVoidAsync(ScriptFunction, fileName, contentType, streamReference);
    }
}
