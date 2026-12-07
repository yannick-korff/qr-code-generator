namespace QrGenerator.Core;

/// <summary>
/// An image that is placed in the middle of the code, for example the logo of a company.
/// It is kept as a data URI, because the SVG embeds it and the browser stores it in that form.
/// </summary>
public sealed class QrLogo
{
    /// <summary>
    /// A larger file would slow down the preview, which holds the image on every drawing,
    /// and it would fill a good part of the local storage of the browser.
    /// </summary>
    public const int MaximumBytes = 512 * 1024;

    /// <summary>
    /// Only these types are accepted. As the SVG goes into the page as markup, the fixed list also makes sure
    /// that nothing else than a known image type can end up in the address of the image.
    /// </summary>
    private static readonly Dictionary<string, string> ContentTypesByExtension = new()
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".svg"] = "image/svg+xml",
        [".webp"] = "image/webp",
    };

    private QrLogo(string dataUri)
    {
        DataUri = dataUri;
    }

    /// <summary>
    /// For example "data:image/png;base64,iVBORw0…".
    /// </summary>
    public string DataUri { get; }

    public static IEnumerable<string> FileExtensions => ContentTypesByExtension.Keys;

    /// <summary>
    /// The type of a chosen file. Some systems do not report a type for SVG files, so the extension decides then.
    /// Returns "" for a type that is not accepted.
    /// </summary>
    public static string ContentTypeOf(string fileName, string reportedContentType)
    {
        if (ContentTypesByExtension.ContainsValue(reportedContentType))
        {
            return reportedContentType;
        }

        return ContentTypesByExtension.GetValueOrDefault(Path.GetExtension(fileName).ToLowerInvariant(), "");
    }

    public static LogoProblem Check(string contentType, long byteCount)
    {
        if (!ContentTypesByExtension.ContainsValue(contentType))
        {
            return LogoProblem.UnsupportedType;
        }

        if (byteCount == 0)
        {
            return LogoProblem.Empty;
        }

        return byteCount > MaximumBytes ? LogoProblem.TooLarge : LogoProblem.None;
    }

    /// <summary>
    /// Use <see cref="Check"/> first. Throws if the image is not accepted.
    /// </summary>
    public static QrLogo Create(string contentType, byte[] data)
    {
        LogoProblem problem = Check(contentType, data.Length);

        if (problem != LogoProblem.None)
        {
            throw new ArgumentException($"The logo is not accepted: {problem}.", nameof(data));
        }

        return new QrLogo($"data:{contentType};base64,{Convert.ToBase64String(data)}");
    }

    /// <summary>
    /// Reads a logo that the browser has stored. Returns null if the text is not an accepted image,
    /// because the stored value can be old or changed by hand.
    /// </summary>
    public static QrLogo? FromDataUri(string? dataUri)
    {
        const string Prefix = "data:";
        const string Separator = ";base64,";

        if (dataUri is null || !dataUri.StartsWith(Prefix))
        {
            return null;
        }

        int separatorIndex = dataUri.IndexOf(Separator, StringComparison.Ordinal);

        if (separatorIndex < 0)
        {
            return null;
        }

        string contentType = dataUri[Prefix.Length..separatorIndex];
        byte[] data = new byte[dataUri.Length];

        if (!Convert.TryFromBase64String(dataUri[(separatorIndex + Separator.Length)..], data, out int byteCount))
        {
            return null;
        }

        return Check(contentType, byteCount) == LogoProblem.None ? Create(contentType, data[..byteCount]) : null;
    }
}
