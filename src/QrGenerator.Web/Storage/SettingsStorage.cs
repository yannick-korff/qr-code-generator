using Microsoft.JSInterop;

namespace QrGenerator.Web.Storage;

/// <summary>
/// Remembers the settings and the logo in the local storage of the browser, so the next visit starts with the same design.
/// The content is never stored, because it can hold a WiFi password or personal data.
/// </summary>
/// <remarks>
/// The local storage stays on this computer and is not sent to any server.
/// If the browser blocks it, for example in a private window, the settings are simply not remembered.
/// </remarks>
public sealed class SettingsStorage
{
    public const string LoadFunction = "qrGenerator.loadSettings";
    public const string SaveFunction = "qrGenerator.saveSettings";
    public const string LoadLogoFunction = "qrGenerator.loadLogo";
    public const string SaveLogoFunction = "qrGenerator.saveLogo";
    public const string RemoveLogoFunction = "qrGenerator.removeLogo";

    private readonly IJSRuntime javaScript;

    public SettingsStorage(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    /// <summary>
    /// Changes nothing if no settings were stored yet.
    /// </summary>
    public async Task LoadAsync(QrSettings settings)
    {
        string? text = await javaScript.InvokeAsync<string?>(LoadFunction);

        if (!string.IsNullOrEmpty(text))
        {
            SettingsValues.Read(ShareValues.Parse(text), settings);
        }
    }

    public async Task SaveAsync(QrSettings settings)
    {
        await javaScript.InvokeVoidAsync(SaveFunction, SettingsValues.ToText(settings));
    }

    /// <summary>
    /// Returns null if no logo is stored or the stored value is not an accepted image.
    /// </summary>
    public async Task<QrLogo?> LoadLogoAsync()
    {
        return QrLogo.FromDataUri(await javaScript.InvokeAsync<string?>(LoadLogoFunction));
    }

    public async Task SaveLogoAsync(QrLogo logo)
    {
        await javaScript.InvokeVoidAsync(SaveLogoFunction, logo.DataUri);
    }

    public async Task RemoveLogoAsync()
    {
        await javaScript.InvokeVoidAsync(RemoveLogoFunction);
    }
}
