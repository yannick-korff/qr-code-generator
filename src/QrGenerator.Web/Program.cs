using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using QrGenerator.Web;

// The app creates the codes in the browser and talks to no server.
// The services need the browser, because Blazor can neither save a file, print the page nor use the clipboard or the local storage.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped<FileDownloader>();
builder.Services.AddScoped<ClipboardWriter>();
builder.Services.AddScoped<SettingsStorage>();
builder.Services.AddScoped<PagePrinter>();

await builder.Build().RunAsync();
