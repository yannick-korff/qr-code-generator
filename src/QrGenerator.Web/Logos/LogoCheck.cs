namespace QrGenerator.Web.Logos;

/// <summary>
/// The result of reading the code with its logo back.
/// </summary>
public enum LogoCheck
{
    NotChecked,
    Readable,
    NotReadable,

    /// <summary>The browser could not draw the logo, so the code could not be read back.</summary>
    Failed,
}
