using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using QrGenerator.Web.Pages;

namespace QrGenerator.Web.Tests;

/// <summary>
/// Uses the logo like a user: a file is chosen, the code is checked, saved, copied and the logo is removed again.
/// The browser draws the logo, so the tests give the answers of the script themselves.
/// </summary>
public class LogoTests : BunitContext
{
    private const string Address = "https://example.com";
    private const int CheckPixelsPerModule = 4;

    private static readonly QrLogo SomeLogo = QrLogo.Create("image/png", [1, 2, 3, 4]);

    public LogoTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<FileDownloader>();
        Services.AddScoped<ClipboardWriter>();
        Services.AddScoped<ImageSharer>();
        Services.AddScoped<SettingsStorage>();
        Services.AddScoped<PagePrinter>();
        Services.AddScoped<LogoPainter>();
    }

    private IRenderedComponent<Home> RenderPageWithAddress()
    {
        IRenderedComponent<Home> page = Render<Home>(parameters => parameters.Add(home => home.TypingPause, TimeSpan.Zero));
        Field(page, "Web address").Input("example.com");
        return page;
    }

    private static void ChooseLogo(IRenderedComponent<Home> page, byte[] data, string fileName, string contentType)
    {
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary(data, fileName, contentType: contentType));
    }

    private static IElement Field(IRenderedComponent<Home> page, string label)
    {
        IElement labelElement = page.FindAll("label").Single(element => element.TextContent.Trim().StartsWith(label));
        return labelElement.QuerySelector("input, select, textarea")!;
    }

    private static IElement Button(IRenderedComponent<Home> page, string text)
    {
        return page.FindAll("button").Single(button => button.TextContent.Trim() == text);
    }

    private static List<string> Messages(IRenderedComponent<Home> page)
    {
        return page.FindAll(".message").Select(message => message.TextContent).ToList();
    }

    /// <summary>
    /// The gray image that the script would give for an opaque white logo, which covers the modules in the middle.
    /// </summary>
    private static byte[] GrayCodeUnderAWhiteLogo()
    {
        QrSymbol symbol = QrSymbol.TryEncode(Address, ErrorCorrection.H)!;
        LogoArea area = LogoArea.For(symbol, new QrSettings().LogoSize);
        int quietZone = new QrSettings().QuietZone;
        int width = (symbol.Size + 2 * quietZone) * CheckPixelsPerModule;
        var gray = new byte[width * width];

        for (int y = 0; y < width; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int column = x / CheckPixelsPerModule - quietZone;
                int row = y / CheckPixelsPerModule - quietZone;
                bool isInside = column >= 0 && row >= 0 && column < symbol.Size && row < symbol.Size;
                bool isDark = isInside && !area.Contains(column, row) && symbol.IsDark(column, row);
                gray[y * width + x] = isDark ? (byte)0 : (byte)255;
            }
        }

        return gray;
    }

    [Fact]
    public void AChosenLogoIsPlacedInTheCodeWithErrorCorrectionH()
    {
        IRenderedComponent<Home> page = RenderPageWithAddress();

        ChooseLogo(page, [1, 2, 3, 4], "logo.png", "image/png");

        page.WaitForAssertion(() => Assert.Single(page.FindAll(".qr-preview svg image")));
        Assert.Contains("error correction H", page.Find(".summary").TextContent);
        Assert.True(Field(page, "Error correction").HasAttribute("disabled"));
        Assert.Equal("H (30 %)", Field(page, "Error correction").TextContent.Trim());
        Assert.False(Field(page, "Logo size").HasAttribute("disabled"));
        Assert.Equal("data:image/png;base64,AQIDBA==", page.Find(".logo-thumbnail").GetAttribute("src"));
        Assert.Contains("A copied link does not contain the logo.", Messages(page));
        Assert.Equal("data:image/png;base64,AQIDBA==", JSInterop.VerifyInvoke(SettingsStorage.SaveLogoFunction).Arguments[0]);
    }

    [Theory]
    [InlineData("notes.txt", "text/plain", 10, "This file is not used as a logo.")]
    [InlineData("logo.png", "image/png", QrLogo.MaximumBytes + 1, "The logo is larger than 512 KB.")]
    public void AFileThatIsNotAcceptedIsReported(string fileName, string contentType, int byteCount, string message)
    {
        IRenderedComponent<Home> page = RenderPageWithAddress();

        ChooseLogo(page, new byte[byteCount], fileName, contentType);

        page.WaitForAssertion(() => Assert.Contains(Messages(page), text => text.StartsWith(message)));
        Assert.Empty(page.FindAll(".qr-preview svg image"));
        Assert.Empty(JSInterop.Invocations[SettingsStorage.SaveLogoFunction]);
    }

    [Fact]
    public void ACodeThatIsReadBackIsConfirmed()
    {
        JSInterop.Setup<byte[]?>(LogoPainter.GrayFunction, _ => true).SetResult(GrayCodeUnderAWhiteLogo());
        IRenderedComponent<Home> page = RenderPageWithAddress();

        ChooseLogo(page, [1, 2, 3, 4], "logo.png", "image/png");

        page.WaitForAssertion(() => Assert.Contains("The code was read back with the logo.", Messages(page)));
    }

    [Fact]
    public void ACodeThatCannotBeReadBackIsWarnedAbout()
    {
        byte[] white = Enumerable.Repeat((byte)255, GrayCodeUnderAWhiteLogo().Length).ToArray();
        JSInterop.Setup<byte[]?>(LogoPainter.GrayFunction, _ => true).SetResult(white);
        IRenderedComponent<Home> page = RenderPageWithAddress();

        ChooseLogo(page, [1, 2, 3, 4], "logo.png", "image/png");

        page.WaitForAssertion(() => Assert.Contains(Messages(page), text => text.StartsWith("A scanner could not read the code with this logo.")));
    }

    [Fact]
    public void ALogoThatTheBrowserCannotDrawIsReported()
    {
        IRenderedComponent<Home> page = RenderPageWithAddress();

        ChooseLogo(page, [1, 2, 3, 4], "logo.png", "image/png");

        page.WaitForAssertion(() => Assert.Contains(Messages(page), text => text.StartsWith("The browser could not draw the logo")));
    }

    [Fact]
    public void TheRememberedLogoIsUsed()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);

        IRenderedComponent<Home> page = RenderPageWithAddress();

        Assert.Single(page.FindAll(".qr-preview svg image"));
    }

    [Fact]
    public void ASharedLinkShowsNoRememberedLogo()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#link?address=example.com");

        IRenderedComponent<Home> page = Render<Home>(parameters => parameters.Add(home => home.TypingPause, TimeSpan.Zero));

        Assert.Single(page.FindAll(".qr-preview svg"));
        Assert.Empty(page.FindAll(".qr-preview svg image"));
        Assert.Empty(JSInterop.Invocations[SettingsStorage.LoadLogoFunction]);
    }

    [Fact]
    public void RemoveLogoForgetsTheLogo()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        IRenderedComponent<Home> page = RenderPageWithAddress();

        Button(page, "remove logo").Click();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".qr-preview svg image")));
        JSInterop.VerifyInvoke(SettingsStorage.RemoveLogoFunction);
        Assert.False(Field(page, "Error correction").HasAttribute("disabled"));
        Assert.DoesNotContain("A copied link does not contain the logo.", Messages(page));
    }

    [Fact]
    public void SavePngLetsTheBrowserDrawTheLogo()
    {
        byte[] pngFromBrowser = PngWriter.Write(QrSymbol.TryEncode(Address, ErrorCorrection.H)!, new QrSettings());
        JSInterop.Setup<byte[]>(LogoPainter.PngFunction, _ => true).SetResult(pngFromBrowser);
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        IRenderedComponent<Home> page = RenderPageWithAddress();

        Button(page, "save png").Click();

        JSRuntimeInvocation drawing = JSInterop.VerifyInvoke(LogoPainter.PngFunction);
        var box = Assert.IsType<LogoBox>(drawing.Arguments[1]);
        Assert.Equal(SomeLogo.DataUri, box.DataUri);
        Assert.True(box.Size > 0);
        page.WaitForAssertion(() => JSInterop.VerifyInvoke(FileDownloader.ScriptFunction));
    }

    [Fact]
    public void CopyPngHandsTheLogoToTheScript()
    {
        JSInterop.Setup<bool>(ClipboardWriter.ImageScriptFunction, _ => true).SetResult(true);
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        IRenderedComponent<Home> page = RenderPageWithAddress();

        Button(page, "copy png").Click();

        JSRuntimeInvocation copy = JSInterop.VerifyInvoke(ClipboardWriter.ImageScriptFunction);
        Assert.Equal(SomeLogo.DataUri, Assert.IsType<LogoBox>(copy.Arguments[1]).DataUri);
    }
    /// <summary>
    /// The answer of the script for a logo that is opaque over its whole area.
    /// </summary>
    private void MeasureAnOpaqueSquareLogo(int sizePercent)
    {
        LogoArea area = LogoArea.For(QrSymbol.TryEncode(Address, ErrorCorrection.H)!, sizePercent);
        byte[] opacity = Enumerable.Repeat((byte)255, area.Size * area.Size).ToArray();
        JSInterop.Setup<byte[]?>(LogoPainter.OpacityFunction, invocation => (int)invocation.Arguments[1]! == area.Size).SetResult(opacity);
    }

    /// <summary>
    /// The dark modules as the SVG writer draws them for the code with the given border around an opaque square logo.
    /// </summary>
    private static string ExpectedModules(int sizePercent, int border)
    {
        QrSymbol symbol = QrSymbol.TryEncode(Address, ErrorCorrection.H)!;
        LogoArea area = LogoArea.For(symbol, sizePercent);
        byte[] opacity = Enumerable.Repeat((byte)255, area.Size * area.Size).ToArray();
        QrSymbol drawn = LogoBorder.Draw(symbol, area, opacity, border).Symbol;
        return Modules(SvgWriter.Write(drawn, new QrSettings { LogoSize = sizePercent, LogoBorder = border }));
    }

    private static string Modules(string svg)
    {
        return Regex.Match(svg, "<path [^>]*d=\"([^\"]*)\"").Groups[1].Value;
    }

    [Fact]
    public void TheModulesAroundTheLogoAreLight()
    {
        MeasureAnOpaqueSquareLogo(20);
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);

        IRenderedComponent<Home> page = RenderPageWithAddress();

        page.WaitForAssertion(() => Assert.Equal(ExpectedModules(20, 1), Modules(page.Find(".qr-preview").InnerHtml)));
        Assert.NotEqual(ExpectedModules(20, 0), ExpectedModules(20, 1));
        Assert.Equal(SomeLogo.DataUri, JSInterop.VerifyInvoke(LogoPainter.OpacityFunction).Arguments[0]);
    }

    [Fact]
    public void WithoutBorderTheLogoIsNotMeasured()
    {
        MeasureAnOpaqueSquareLogo(20);
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        IRenderedComponent<Home> page = RenderPageWithAddress();
        page.WaitForAssertion(() => Assert.Equal(ExpectedModules(20, 1), Modules(page.Find(".qr-preview").InnerHtml)));

        Field(page, "Logo border").Change("0");

        page.WaitForAssertion(() => Assert.Equal(ExpectedModules(20, 0), Modules(page.Find(".qr-preview").InnerHtml)));
    }

    [Fact]
    public void ABorderThatDoesNotFitIsLeftOutWithAHint()
    {
        MeasureAnOpaqueSquareLogo(20);
        MeasureAnOpaqueSquareLogo(35);
        JSInterop.Setup<string?>(SettingsStorage.LoadLogoFunction).SetResult(SomeLogo.DataUri);
        IRenderedComponent<Home> page = RenderPageWithAddress();

        Field(page, "Logo size").Change("35");

        page.WaitForAssertion(() => Assert.Contains(Messages(page), text => text.StartsWith("The logo border is left out")));
        Assert.Equal(ExpectedModules(35, 0), Modules(page.Find(".qr-preview").InnerHtml));
    }

    [Fact]
    public void TheLogoBorderIsDisabledWithoutLogo()
    {
        IRenderedComponent<Home> page = RenderPageWithAddress();

        Assert.True(Field(page, "Logo border").HasAttribute("disabled"));
        Assert.Empty(JSInterop.Invocations[LogoPainter.OpacityFunction]);
    }
}
