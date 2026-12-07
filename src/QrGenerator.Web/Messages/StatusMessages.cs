using System.Diagnostics;
using System.Text;

namespace QrGenerator.Web.Messages;

/// <summary>
/// The texts below the code. The status line is read out by screen readers,
/// so every text says what happened, without relying on what is shown on the screen.
/// </summary>
public static class StatusMessages
{
    /// <summary>
    /// Below this resolution, a printed PNG looks blurred.
    /// </summary>
    public const int MinimumPrintDotsPerInch = 300;

    public static string ForEmptyContent(ContentType type) => type switch
    {
        ContentType.Link => "Enter a web address to see the code.",
        ContentType.Wifi => "Enter the name of the network to see the code.",
        ContentType.Contact => "Enter at least one field of the contact to see the code.",
        ContentType.Email => "Enter the email address to see the code.",
        ContentType.Phone or ContentType.Sms => "Enter the phone number to see the code.",
        ContentType.Location => "Enter latitude and longitude to see the code.",
        ContentType.Text => "Enter a text to see the code.",
        _ => throw new UnreachableException(),
    };

    public static string ForInvalidContent(ContentType type) => type switch
    {
        ContentType.Link => "This is not a valid web address. It looks like example.com or example.com/page.",
        ContentType.Location =>
            "The latitude must lie between -90 and 90 and the longitude between -180 and 180, for example 52.5163 and 13.3777.",
        ContentType.Contact =>
            "Every additional vCard line needs a name and a value, like NOTE:Hello. BEGIN, END and VERSION are written by the page.",
        _ => throw new UnreachableException(),
    };

    public static string ForTooLong(ErrorCorrection errorCorrection)
    {
        string advice = errorCorrection == ErrorCorrection.L
            ? "Only a shorter content helps."
            : "A lower error correction or a shorter content helps.";

        return $"The content is too long for a QR code with error correction {errorCorrection}. {advice}";
    }

    /// <summary>
    /// For example "Version 2, 25 × 25 modules, error correction Q (raised from M), 20 bytes".
    /// </summary>
    public static string ForSymbol(QrSymbol symbol, ErrorCorrection chosenErrorCorrection, string payload)
    {
        string errorCorrection = symbol.ErrorCorrection == chosenErrorCorrection
            ? $"error correction {symbol.ErrorCorrection}"
            : $"error correction {symbol.ErrorCorrection} (raised from {chosenErrorCorrection})";

        int bytes = Encoding.UTF8.GetByteCount(payload);
        string byteText = bytes == 1 ? "1 byte" : $"{bytes} bytes";

        return $"Version {symbol.Version}, {symbol.Size} × {symbol.Size} modules, {errorCorrection}, {byteText}";
    }

    /// <summary>
    /// For example "PNG: 1015 × 1015 px, 645 dpi at 40 mm".
    /// </summary>
    public static string ForPngSize(int width, int dotsPerInch, int printWidth)
    {
        return $"PNG: {width} × {width} px, {dotsPerInch} dpi at {printWidth} mm";
    }

    public static string ForLowPrintResolution(int dotsPerInch, int printWidth)
    {
        return $"At {printWidth} mm, the PNG has only {dotsPerInch} dpi and looks blurred when printed. "
            + "A larger PNG width or the SVG gives a sharp print.";
    }

    public static string ForColors(ColorWarning warning) => warning switch
    {
        ColorWarning.LowContrast =>
            $"The colors have too little contrast, many scanners need at least {QrSettings.MinimumContrast}:1.",
        ColorWarning.Inverted =>
            "The modules are lighter than the background. Many scanners cannot read such a code.",
        ColorWarning.None => "",
        _ => throw new UnreachableException(),
    };

    public static string ForLogoProblem(LogoProblem problem) => problem switch
    {
        LogoProblem.UnsupportedType => "This file is not used as a logo. Choose a PNG, JPG, SVG or WebP image.",
        LogoProblem.TooLarge => $"The logo is larger than {QrLogo.MaximumBytes / 1024} KB. A smaller file keeps the page fast.",
        LogoProblem.Empty => "The file of the logo is empty.",
        LogoProblem.None => "",
        _ => throw new UnreachableException(),
    };

    public static string ForLogoCheck(LogoCheck check) => check switch
    {
        LogoCheck.Readable => "The code was read back with the logo.",
        LogoCheck.NotReadable =>
            "A scanner could not read the code with this logo. A smaller logo, a larger quiet zone or more contrast helps.",
        LogoCheck.Failed => "The browser could not draw the logo, so the code was not checked. Scan it with a phone before you use it.",
        LogoCheck.NotChecked => "",
        _ => throw new UnreachableException(),
    };

    /// <summary>
    /// The light border around the logo is narrower than chosen, because the logo and its border would hide
    /// more modules than the error correction can be relied on to restore.
    /// </summary>
    public static string ForNarrowerLogoBorder(int width) => width == 0
        ? "The logo border is left out, as the code could otherwise not be read for sure. A smaller logo leaves room for it."
        : $"The logo border is {width} module wide, as the code could otherwise not be read for sure. A smaller logo leaves room for a wider one.";

    public static string ForSaved(string fileName) => $"Saved {fileName}.";

    public static string ForPngWithLogoFailure()
    {
        return "The browser could not draw the logo into the PNG. The SVG contains the logo as well.";
    }

    public static string ForCopiedPng() => "Copied the PNG to the clipboard.";

    public static string ForCopyPngFailure()
    {
        return "The PNG could not be copied, because the browser does not allow images in the clipboard. Saving it still works.";
    }

    public static string ForSharedPng(string fileName) => $"Shared {fileName}.";

    public static string ForShareFailure(ShareResult result) => result switch
    {
        ShareResult.Unsupported => "This browser cannot share images. Use copy png or save png instead.",
        _ => "The PNG could not be shared. Use copy png or save png instead.",
    };

    public static string ForCopiedLink(bool containsPassword)
    {
        return containsPassword
            ? "Link copied. It contains all inputs, including the WiFi password."
            : "Link copied. It contains all inputs.";
    }

    public static string ForCopyLinkFailure()
    {
        return "The link could not be copied, because the browser does not allow access to the clipboard.";
    }
}
