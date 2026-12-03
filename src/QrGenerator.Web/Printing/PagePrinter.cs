using Microsoft.JSInterop;

namespace QrGenerator.Web.Printing;

/// <summary>
/// Opens the print dialog of the browser, like Ctrl+P. Blazor cannot do this on its own.
/// What is printed is decided by the print rules in app.css: only the code and its size.
/// </summary>
public sealed class PagePrinter
{
    public const string ScriptFunction = "print";

    private readonly IJSRuntime javaScript;

    public PagePrinter(IJSRuntime javaScript)
    {
        this.javaScript = javaScript;
    }

    public async Task PrintAsync()
    {
        await javaScript.InvokeVoidAsync(ScriptFunction);
    }
}
