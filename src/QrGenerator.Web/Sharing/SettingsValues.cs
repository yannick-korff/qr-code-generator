using System.Globalization;

namespace QrGenerator.Web.Sharing;

/// <summary>
/// The settings as named values, for example "ecc=M&amp;zone=4&amp;color=000000".
/// The same format is used in a shared link and in the settings that the browser remembers.
/// </summary>
public static class SettingsValues
{
    public static void Write(ShareValues values, QrSettings settings)
    {
        values["ecc"] = settings.ErrorCorrection.ToString();
        values["raise"] = ShareValues.FromBool(settings.RaiseErrorCorrection);
        values["zone"] = settings.QuietZone.ToString(CultureInfo.InvariantCulture);
        values["color"] = settings.Foreground.ToHex().TrimStart('#');
        values["background"] = settings.Background.ToHex().TrimStart('#');
        values["transparent"] = ShareValues.FromBool(settings.TransparentBackground);
        values["png"] = settings.PngWidth.ToString(CultureInfo.InvariantCulture);
        values["print"] = settings.PrintWidth.ToString(CultureInfo.InvariantCulture);
        values["logoSize"] = settings.LogoSize.ToString(CultureInfo.InvariantCulture);
        values["logoBorder"] = settings.LogoBorder.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A missing or invalid value gets its default, not the value that the settings had before.
    /// So a link shows the same code for everybody, whatever settings the browser remembers.
    /// </summary>
    public static void Read(ShareValues values, QrSettings settings)
    {
        var defaults = new QrSettings();
        settings.ErrorCorrection = values.GetEnum("ecc", defaults.ErrorCorrection);
        settings.RaiseErrorCorrection = values.GetBool("raise", defaults.RaiseErrorCorrection);
        settings.QuietZone = values.GetInt("zone", defaults.QuietZone, 0, QrSettings.MaximumQuietZone);
        settings.Foreground = values.GetColor("color", defaults.Foreground);
        settings.Background = values.GetColor("background", defaults.Background);
        settings.TransparentBackground = values.GetBool("transparent", defaults.TransparentBackground);
        settings.PrintWidth = values.GetInt("print", defaults.PrintWidth, QrSettings.MinimumPrintWidth, QrSettings.MaximumPrintWidth);
        settings.PngWidth = values.GetInt("png", defaults.PngWidth, 0, int.MaxValue);
        settings.LogoSize = values.GetInt("logoSize", defaults.LogoSize, 0, 100);
        settings.LogoBorder = values.GetInt("logoBorder", defaults.LogoBorder, 0, 100);
    }

    public static string ToText(QrSettings settings)
    {
        var values = new ShareValues();
        Write(values, settings);
        return values.ToText();
    }
}
