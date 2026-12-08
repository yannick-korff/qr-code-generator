using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using QrGenerator.Web.Pages;

namespace QrGenerator.Web.Tests;

/// <summary>
/// Renders the whole page and uses it like a user: fields are filled in, buttons are clicked,
/// and the saved files and the copied link are taken from the calls of the script.
/// </summary>
public class HomeTests : BunitContext
{
    public HomeTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<FileDownloader>();
        Services.AddScoped<ClipboardWriter>();
        Services.AddScoped<ImageSharer>();
        Services.AddScoped<SettingsStorage>();
        Services.AddScoped<PagePrinter>();
        Services.AddScoped<LogoPainter>();
    }

    private static IElement Button(IRenderedComponent<Home> page, string text)
    {
        return page.FindAll("button").Single(button => button.TextContent.Trim() == text);
    }

    /// <summary>
    /// A link is chosen when the page opens. The kind text is only chosen if it is not chosen yet,
    /// because a click on its button would end a running pause in typing.
    /// </summary>
    private static void EnterText(IRenderedComponent<Home> page, string text)
    {
        if (Button(page, "text").GetAttribute("aria-pressed") != "true")
        {
            Button(page, "text").Click();
        }

        page.Find("textarea").Input(text);
    }

    private static string Status(IRenderedComponent<Home> page)
    {
        return page.Find("[role=status]").TextContent;
    }

    private static IElement Field(IRenderedComponent<Home> page, string label)
    {
        IElement labelElement = page.FindAll("label").Single(element => element.TextContent.Trim().StartsWith(label));
        return labelElement.QuerySelector("input, select, textarea")!;
    }

    /// <summary>
    /// Without the pause in typing, the page calculates the code at once, so the tests need not wait.
    /// With the pause, the delayed calculation would run on another thread in the tests and race with
    /// the clicks of the test. Only the tests of the pause itself render the page with a pause.
    /// </summary>
    private IRenderedComponent<Home> RenderPage()
    {
        return Render<Home>(parameters => parameters.Add(page => page.TypingPause, TimeSpan.Zero));
    }

    private IRenderedComponent<Home> RenderPageWithPause(TimeSpan typingPause)
    {
        return Render<Home>(parameters => parameters.Add(page => page.TypingPause, typingPause));
    }

    [Fact]
    public void AnEmptyPageAsksForContentAndCannotSave()
    {
        IRenderedComponent<Home> page = RenderPage();

        Assert.Equal("true", Button(page, "link").GetAttribute("aria-pressed"));
        Assert.Equal("Enter a web address to see the code.", page.Find(".empty-code").TextContent);
        Assert.Empty(page.FindAll(".qr-preview"));
        Assert.True(Button(page, "save svg").HasAttribute("disabled"));
        Assert.True(Button(page, "save png").HasAttribute("disabled"));
        Assert.True(Button(page, "share").HasAttribute("disabled"));
        Assert.True(Button(page, "copy link").HasAttribute("disabled"));
    }

    [Fact]
    public void ATextShowsTheCodeWithItsSize()
    {
        IRenderedComponent<Home> page = RenderPage();

        EnterText(page, "hello");

        Assert.Single(page.FindAll(".qr-preview svg"));
        Assert.Equal("Version 1, 21 × 21 modules, error correction H (raised from M), 5 bytes", page.Find(".summary").TextContent);
        Assert.Equal("PNG: 1015 × 1015 px, 645 dpi at 40 mm", page.Find(".png-size").TextContent);
        Assert.False(Button(page, "save svg").HasAttribute("disabled"));
    }

    [Fact]
    public void TheKindOfContentIsSwitchedWithTheButtons()
    {
        IRenderedComponent<Home> page = RenderPage();

        Button(page, "wifi").Click();

        Assert.Equal("true", Button(page, "wifi").GetAttribute("aria-pressed"));
        Assert.Equal("false", Button(page, "text").GetAttribute("aria-pressed"));
        Assert.Equal("Enter the name of the network to see the code.", page.Find(".empty-code").TextContent);

        Field(page, "Network name").Input("Home");
        Assert.Single(page.FindAll(".qr-preview svg"));
    }

    [Fact]
    public void AWifiPasswordIsWarnedAboutBeforeSharing()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();
        Field(page, "Network name").Input("Home");

        Assert.DoesNotContain(page.FindAll(".message.warning"), element => element.TextContent.Contains("password"));

        Field(page, "Password").Input("secret");

        Assert.Contains(page.FindAll(".message.warning"), element => element.TextContent == "A copied link contains the WiFi password.");
    }

    [Fact]
    public void ThePasswordFieldIsDisabledForAnOpenNetwork()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();

        Field(page, "Security").Change(WifiSecurity.None.ToString());

        Assert.True(Field(page, "Password").HasAttribute("disabled"));
    }

    [Fact]
    public void CopyLinkCopiesALinkWithAllInputs()
    {
        JSInterop.Setup<bool>(ClipboardWriter.TextScriptFunction, _ => true).SetResult(true);
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();
        Field(page, "Network name").Input("Home");
        Field(page, "Password").Input("secret");

        Button(page, "copy link").Click();

        JSRuntimeInvocation copy = JSInterop.VerifyInvoke(ClipboardWriter.TextScriptFunction);
        Assert.Equal("http://localhost/#wifi?ssid=Home&security=Wpa&hidden=0&password=secret"
            + "&ecc=M&raise=1&zone=4&color=000000&background=ffffff&transparent=0&png=1024&print=40&logoSize=20&logoBorder=1",
            copy.Arguments[0]);
        Assert.Equal("Link copied. It contains all inputs, including the WiFi password.", Status(page));
    }

    [Fact]
    public void ABlockedClipboardIsReported()
    {
        JSInterop.Setup<bool>(ClipboardWriter.TextScriptFunction, _ => true).SetResult(false);
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "copy link").Click();

        Assert.StartsWith("The link could not be copied", Status(page));
        Assert.DoesNotContain("info", page.Find("[role=status]").ClassList);
    }

    [Fact]
    public void ASharedLinkFillsInTheInputs()
    {
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo("http://localhost/#contact?firstName=Erika&city=K%C3%B6ln&ecc=Q&zone=2");

        IRenderedComponent<Home> page = RenderPage();

        Assert.Equal("true", Button(page, "contact").GetAttribute("aria-pressed"));
        Assert.Equal("Erika", Field(page, "First name").GetAttribute("value"));
        Assert.Equal("Köln", Field(page, "City").GetAttribute("value"));
        Assert.Equal("Q", Field(page, "Error correction").GetAttribute("value"));
        Assert.Equal("2", Field(page, "Quiet zone").GetAttribute("value"));
        Assert.Single(page.FindAll(".qr-preview svg"));
    }

    [Fact]
    public void AContactShowsTheBasicFieldsUntilMoreAreWanted()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "contact").Click();

        Assert.Equal(11, page.FindAll(".contact-row input").Count);
        Assert.Empty(page.FindAll(".field-group"));

        Button(page, "more fields").Click();

        Assert.Equal(30, page.FindAll(".contact-row input").Count);
        Assert.Equal(2, page.FindAll(".input-column textarea").Count);
        Assert.Equal("true", Button(page, "fewer fields").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void HiddenFieldsStayInTheCodeAndAreCounted()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "contact").Click();
        Button(page, "more fields").Click();
        Field(page, "Nickname").Input("Eri");
        Field(page, "Department").Input("Sales");

        Button(page, "fewer fields").Click();

        Assert.Equal("false", Button(page, "more fields (2 filled)").GetAttribute("aria-expanded"));
        Assert.Single(page.FindAll(".qr-preview svg"));
    }

    [Fact]
    public void AContactLinkWithMoreFieldsShowsThemAll()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#contact?firstName=Erika&nickname=Eri");

        IRenderedComponent<Home> page = RenderPage();

        Assert.Equal("Eri", Field(page, "Nickname").GetAttribute("value"));
        Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == "fewer fields");
    }

    [Fact]
    public void AContactLinkPastedIntoTheOpenFormShowsAllFields()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "contact").Click();

        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#contact?firstName=Erika&nickname=Eri");

        page.WaitForAssertion(() => Assert.Equal("Eri", Field(page, "Nickname").GetAttribute("value")));
        Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == "fewer fields");
    }

    [Fact]
    public void AWrongAdditionalLineIsReported()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "contact").Click();
        Button(page, "more fields").Click();

        Field(page, "Additional vCard lines").Input("END:VCARD");

        Assert.Empty(page.FindAll(".qr-preview"));
        Assert.StartsWith("Every additional vCard line needs a name and a value", page.Find(".code-card .message").TextContent);
    }

    [Fact]
    public void ALinkPastedIntoTheOpenPageIsLoaded()
    {
        IRenderedComponent<Home> page = RenderPage();

        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#text?text=pasted");

        page.WaitForAssertion(() => Assert.Equal("pasted", page.Find("textarea").GetAttribute("value")));
    }

    [Fact]
    public void SaveSvgDownloadsTheShownCode()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "save svg").Click();

        JSRuntimeInvocation download = JSInterop.VerifyInvoke(FileDownloader.ScriptFunction);
        Assert.Equal("text-hello.svg", download.Arguments[0]);
        Assert.Equal("image/svg+xml", download.Arguments[1]);
        Assert.StartsWith("<svg", System.Text.Encoding.UTF8.GetString(ReadStream(download.Arguments[2])));
        Assert.Equal("Saved text-hello.svg.", Status(page));
    }

    [Fact]
    public void SavePngDownloadsAPngFile()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "save png").Click();

        JSRuntimeInvocation download = JSInterop.VerifyInvoke(FileDownloader.ScriptFunction);
        Assert.Equal("text-hello.png", download.Arguments[0]);
        Assert.Equal("image/png", download.Arguments[1]);
        Assert.Equal([137, 80, 78, 71], ReadStream(download.Arguments[2])[..4]);
    }

    [Fact]
    public void TheCodeIsCalculatedAfterAPauseInTyping()
    {
        IRenderedComponent<Home> page = RenderPageWithPause(TimeSpan.FromMilliseconds(500));
        EnterText(page, "hello");
        page.WaitForAssertion(() => Assert.EndsWith("5 bytes", page.Find(".summary").TextContent));

        EnterText(page, "hello world");

        page.WaitForAssertion(() =>
        {
            Assert.Equal("true", page.Find(".code-card").GetAttribute("aria-busy"));
            Assert.Contains("outdated", page.Find(".qr-preview").ClassList);
            Assert.EndsWith("5 bytes", page.Find(".summary").TextContent);
        });

        page.WaitForAssertion(() =>
        {
            Assert.Equal("false", page.Find(".code-card").GetAttribute("aria-busy"));
            Assert.DoesNotContain("outdated", page.Find(".qr-preview").ClassList);
            Assert.EndsWith("11 bytes", page.Find(".summary").TextContent);
        }, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SavingDuringThePauseUsesTheLatestText()
    {
        // The page starts with a code from a link, and the pause is so long that it does not end during the test.
        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#text?text=hello");
        IRenderedComponent<Home> page = RenderPageWithPause(TimeSpan.FromMinutes(1));
        EnterText(page, "hello world");

        Button(page, "save svg").Click();

        page.WaitForAssertion(() => JSInterop.VerifyInvoke(FileDownloader.ScriptFunction));
        JSRuntimeInvocation download = JSInterop.VerifyInvoke(FileDownloader.ScriptFunction);
        string expected = SvgWriter.Write(QrSymbol.TryEncodeWithHighestErrorCorrection("hello world", ErrorCorrection.M)!, new QrSettings());
        Assert.Equal(expected, System.Text.Encoding.UTF8.GetString(ReadStream(download.Arguments[2])));
        Assert.EndsWith("11 bytes", page.Find(".summary").TextContent);
    }

    [Fact]
    public void ATooLongTextIsReported()
    {
        IRenderedComponent<Home> page = RenderPage();
        Field(page, "Error correction").Change(ErrorCorrection.H.ToString());

        EnterText(page, new string('x', 2000));

        Assert.Empty(page.FindAll(".qr-preview"));
        Assert.StartsWith("The content is too long for a QR code with error correction H.", page.Find(".code-card .message").TextContent);
        Assert.True(Button(page, "save svg").HasAttribute("disabled"));
    }

    [Fact]
    public void SimilarColorsAreWarnedAbout()
    {
        IRenderedComponent<Home> page = RenderPage();

        Field(page, "Color").Input("#dddddd");

        Assert.StartsWith("The colors have too little contrast", page.Find(".message.warning").TextContent);
    }

    [Theory]
    [InlineData("#000", "#000000")]
    [InlineData("1D4ED8", "#1d4ed8")]
    [InlineData("black", "#123456")]
    public void TheColorCanBeTypedAsHexCode(string typed, string expectedColor)
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");
        page.Find("[aria-label='Color as hex code']").Change("#123456");

        page.Find("[aria-label='Color as hex code']").Change(typed);

        Assert.Equal(expectedColor, Field(page, "Color").GetAttribute("value"));
        Assert.Equal(expectedColor, page.Find("[aria-label='Color as hex code']").GetAttribute("value"));
        Assert.Contains($"fill=\"{expectedColor}\"", page.Find(".qr-preview svg").OuterHtml);
    }

    [Theory]
    [InlineData("link", "Web address", "example.com", "https://example.com")]
    [InlineData("email", "Email address", "info@example.com", "mailto:info@example.com")]
    [InlineData("phone", "Phone number", "+49 30 123456", "tel:+4930123456")]
    [InlineData("sms", "Phone number", "0170 1234567", "SMSTO:01701234567:")]
    public void EveryKindOfContentGivesACode(string kind, string field, string input, string payload)
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, kind).Click();
        Assert.Empty(page.FindAll(".qr-preview"));

        Field(page, field).Input(input);

        Assert.Single(page.FindAll(".qr-preview svg"));
        Assert.EndsWith($"{payload.Length} bytes", page.Find(".summary").TextContent);
    }

    [Fact]
    public void TheLinkShowsTheAddressThatPhonesOpen()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "link").Click();

        Field(page, "Web address").Input("example.com/page");

        Assert.Contains(page.FindAll(".hint"), hint => hint.TextContent == "Phones that scan the code open https://example.com/page");
    }

    [Fact]
    public void AnInvalidLinkIsReported()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "link").Click();

        Field(page, "Web address").Input("example .com");

        Assert.Empty(page.FindAll(".qr-preview"));
        Assert.StartsWith("This is not a valid web address.", page.Find(".code-card .message").TextContent);
    }

    [Fact]
    public void InvalidCoordinatesAreReported()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "location").Click();

        Field(page, "Latitude").Input("95");

        Assert.Equal("Enter latitude and longitude to see the code.", page.Find(".empty-code").TextContent);

        Field(page, "Longitude").Input("13.4");

        Assert.Empty(page.FindAll(".qr-preview"));
        Assert.StartsWith("The latitude must lie between -90 and 90", page.Find(".code-card .message").TextContent);

        Field(page, "Latitude").Input("52,52");

        Assert.Single(page.FindAll(".qr-preview svg"));
    }

    [Fact]
    public void ThePasswordIsHiddenUntilShown()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();

        Assert.Equal("password", Field(page, "Password").GetAttribute("type"));

        Assert.Equal("false", Button(page, "show password").GetAttribute("aria-pressed"));

        Button(page, "show password").Click();

        Assert.Equal("text", Field(page, "Password").GetAttribute("type"));
        Assert.Equal("true", Button(page, "show password").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void TheErrorCorrectionIsOnlyRaisedIfWanted()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Field(page, "Raise the error correction").Change(false);

        Assert.Equal("Version 1, 21 × 21 modules, error correction M, 5 bytes", page.Find(".summary").TextContent);
    }

    [Fact]
    public void ALowPrintResolutionIsWarnedAbout()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Field(page, "PNG width").Change("256");
        Field(page, "Print width").Change("200");

        Assert.Equal("PNG: 232 × 232 px, 29 dpi at 200 mm", page.Find(".png-size").TextContent);
        Assert.Contains(page.FindAll(".message.warning"), element => element.TextContent.StartsWith("At 200 mm, the PNG has only 29 dpi"));
    }

    [Fact]
    public void ATransparentBackgroundIsLeftOutOfTheSvg()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Field(page, "Transparent background").Change(true);

        Assert.Empty(page.FindAll(".qr-preview svg rect"));
        Assert.Contains("background: #ffffff", page.Find(".qr-preview").GetAttribute("style"));
    }

    [Fact]
    public void CopyPngPutsTheImageIntoTheClipboard()
    {
        JSInterop.Setup<bool>(ClipboardWriter.ImageScriptFunction, _ => true).SetResult(true);
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "copy png").Click();

        JSRuntimeInvocation copy = JSInterop.VerifyInvoke(ClipboardWriter.ImageScriptFunction);
        Assert.Equal([137, 80, 78, 71], ReadStream(copy.Arguments[0])[..4]);
        Assert.Equal("Copied the PNG to the clipboard.", Status(page));
    }

    [Fact]
    public void ShareHandsThePngToTheShareMenu()
    {
        JSInterop.Setup<string>(ImageSharer.ScriptFunction, _ => true).SetResult("shared");
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "share").Click();

        JSRuntimeInvocation share = JSInterop.VerifyInvoke(ImageSharer.ScriptFunction);
        Assert.Equal("text-hello.png", share.Arguments[0]);
        Assert.Equal([137, 80, 78, 71], ReadStream(share.Arguments[1])[..4]);
        Assert.Equal("Shared text-hello.png.", Status(page));
    }

    [Theory]
    [InlineData("unsupported", "This browser cannot share images. Use copy png or save png instead.")]
    [InlineData("failed", "The PNG could not be shared. Use copy png or save png instead.")]
    [InlineData("canceled", "")]
    public void TheResultOfSharingIsReported(string result, string expectedStatus)
    {
        JSInterop.Setup<string>(ImageSharer.ScriptFunction, _ => true).SetResult(result);
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "share").Click();

        Assert.Equal(expectedStatus, Status(page));
    }

    [Fact]
    public void ABrowserWithoutImagesInTheClipboardIsReported()
    {
        JSInterop.Setup<bool>(ClipboardWriter.ImageScriptFunction, _ => true).SetResult(false);
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Button(page, "copy png").Click();

        Assert.StartsWith("The PNG could not be copied", Status(page));
        Assert.DoesNotContain("info", page.Find("[role=status]").ClassList);
    }

    [Fact]
    public void TheFileIsNamedAfterTheContent()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();
        Field(page, "Network name").Input("Home Net");

        Button(page, "save png").Click();

        Assert.Equal("wifi-Home-Net.png", JSInterop.VerifyInvoke(FileDownloader.ScriptFunction).Arguments[0]);
    }

    [Fact]
    public void RememberedSettingsAreUsed()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadFunction).SetResult("ecc=H&zone=2&color=1d4ed8&print=60");

        IRenderedComponent<Home> page = RenderPage();

        Assert.Equal("H", Field(page, "Error correction").GetAttribute("value"));
        Assert.Equal("2", Field(page, "Quiet zone").GetAttribute("value"));
        Assert.Equal("#1d4ed8", Field(page, "Color").GetAttribute("value"));
        Assert.Equal("60", Field(page, "Print width").GetAttribute("value"));
    }

    [Fact]
    public void AChangedSettingIsRemembered()
    {
        IRenderedComponent<Home> page = RenderPage();
        Assert.Empty(JSInterop.Invocations[SettingsStorage.SaveFunction]);

        Field(page, "Quiet zone").Change("6");

        JSRuntimeInvocation save = JSInterop.VerifyInvoke(SettingsStorage.SaveFunction);
        Assert.Contains("zone=6", (string)save.Arguments[0]!);
    }

    [Fact]
    public void TheContentIsNeverRemembered()
    {
        IRenderedComponent<Home> page = RenderPage();
        Button(page, "wifi").Click();
        Field(page, "Network name").Input("Home");
        Field(page, "Password").Input("secret");

        Field(page, "Quiet zone").Change("6");

        string stored = (string)JSInterop.VerifyInvoke(SettingsStorage.SaveFunction).Arguments[0]!;
        Assert.DoesNotContain("Home", stored);
        Assert.DoesNotContain("secret", stored);
    }

    [Fact]
    public void ASharedLinkDoesNotReplaceTheRememberedSettings()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadFunction).SetResult("ecc=H&zone=2");
        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#text?text=hello&ecc=L&zone=8");

        IRenderedComponent<Home> page = RenderPage();

        Assert.Equal("L", Field(page, "Error correction").GetAttribute("value"));
        Assert.Equal("8", Field(page, "Quiet zone").GetAttribute("value"));
        Assert.Empty(JSInterop.Invocations[SettingsStorage.SaveFunction]);
    }

    [Fact]
    public void NothingIsStoredBeforeTheRememberedSettingsAreLoaded()
    {
        var loading = JSInterop.Setup<string?>(SettingsStorage.LoadFunction);

        IRenderedComponent<Home> page = RenderPage();
        Assert.Empty(JSInterop.Invocations[SettingsStorage.SaveFunction]);

        loading.SetResult("zone=2");

        page.WaitForAssertion(() => Assert.Equal("2", Field(page, "Quiet zone").GetAttribute("value")));
        Assert.Empty(JSInterop.Invocations[SettingsStorage.SaveFunction]);
    }

    [Fact]
    public void ResetSettingsRestoresTheDefaults()
    {
        JSInterop.Setup<string?>(SettingsStorage.LoadFunction).SetResult("ecc=H&zone=2&transparent=1");
        IRenderedComponent<Home> page = RenderPage();

        Button(page, "reset settings").Click();

        Assert.Equal("M", Field(page, "Error correction").GetAttribute("value"));
        Assert.Equal("4", Field(page, "Quiet zone").GetAttribute("value"));
        Assert.Contains("ecc=M", (string)JSInterop.VerifyInvoke(SettingsStorage.SaveFunction).Arguments[0]!);
    }

    [Fact]
    public void PrintOpensThePrintDialogWithTheCurrentCode()
    {
        // The page starts with a code from a link, and the pause is so long that it does not end during the test.
        Services.GetRequiredService<NavigationManager>().NavigateTo("http://localhost/#text?text=hello");
        IRenderedComponent<Home> page = RenderPageWithPause(TimeSpan.FromMinutes(1));
        EnterText(page, "hello world");

        Button(page, "print").Click();

        page.WaitForAssertion(() => JSInterop.VerifyInvoke(PagePrinter.ScriptFunction));
        Assert.EndsWith("11 bytes", page.Find(".summary").TextContent);
    }

    [Fact]
    public void ThePrintWidthIsHandedToThePrintRules()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        Field(page, "Print width").Change("55");

        Assert.Contains("--print-width: 55mm", page.Find(".qr-preview").GetAttribute("style"));
    }

    [Fact]
    public void EveryButtonAndFieldHasANameForScreenReaders()
    {
        IRenderedComponent<Home> page = RenderPage();
        EnterText(page, "hello");

        foreach (IElement button in page.FindAll("button"))
        {
            Assert.False(string.IsNullOrWhiteSpace(button.TextContent), button.OuterHtml);
        }

        foreach (IElement field in page.FindAll("input, select, textarea"))
        {
            Assert.NotNull(field.Closest("label"));
        }
    }

    /// <summary>
    /// The download takes the bytes as a stream. The stream is closed after the call,
    /// but a closed MemoryStream still gives its content.
    /// </summary>
    private static byte[] ReadStream(object? argument)
    {
        var reference = Assert.IsType<DotNetStreamReference>(argument);
        var stream = Assert.IsType<MemoryStream>(reference.Stream);
        return stream.ToArray();
    }
}
