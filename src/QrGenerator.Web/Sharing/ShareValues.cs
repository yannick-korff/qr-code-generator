using System.Globalization;

namespace QrGenerator.Web.Sharing;

/// <summary>
/// The inputs in a shared link, each with a name, for example "ssid=Home&amp;security=Wpa".
/// The same class is used by RF EMC Calc.
/// </summary>
/// <remarks>
/// A link can be old or edited by hand. So every value is checked when it is read, and a missing or
/// invalid value keeps the default. Because the values have names, an old link still works
/// when the app gets a new input later.
/// </remarks>
public sealed class ShareValues
{
    private readonly Dictionary<string, string> values = [];

    /// <summary>
    /// Sets a value. The values are read with the methods below, which check them.
    /// </summary>
    public string this[string name]
    {
        set => values[name] = value;
    }

    /// <summary>
    /// Writes all values into one text for the link. Special characters like ü, &amp; or # are escaped.
    /// </summary>
    public string ToText()
    {
        IEnumerable<string> pairs = values.Select(pair =>
            Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value));

        return string.Join("&", pairs);
    }

    /// <summary>
    /// Reads the values from the text of a link. Parts without a "=" are skipped.
    /// </summary>
    public static ShareValues Parse(string text)
    {
        ShareValues result = new();

        foreach (string pair in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separatorIndex = pair.IndexOf('=');

            if (separatorIndex <= 0)
            {
                continue;
            }

            string name = Uri.UnescapeDataString(pair[..separatorIndex]);
            string value = Uri.UnescapeDataString(pair[(separatorIndex + 1)..]);
            result.values[name] = value;
        }

        return result;
    }

    public string Get(string name, string fallback)
    {
        return values.GetValueOrDefault(name, fallback);
    }

    /// <summary>
    /// An enum, written with the name of the value, for example "Wpa".
    /// </summary>
    public TEnum GetEnum<TEnum>(string name, TEnum fallback)
        where TEnum : struct, Enum
    {
        // Only the exact name counts. Enum.TryParse alone would also take numbers like "2".
        if (!values.TryGetValue(name, out string? value) || !Enum.GetNames<TEnum>().Contains(value))
        {
            return fallback;
        }

        return Enum.Parse<TEnum>(value);
    }

    public int GetInt(string name, int fallback, int minimum, int maximum)
    {
        if (values.TryGetValue(name, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result)
            && result >= minimum && result <= maximum)
        {
            return result;
        }

        return fallback;
    }

    public RgbColor GetColor(string name, RgbColor fallback)
    {
        return RgbColor.TryParse(values.GetValueOrDefault(name), out RgbColor color) ? color : fallback;
    }

    /// <summary>
    /// A checkbox, written as 1 or 0.
    /// </summary>
    public bool GetBool(string name, bool fallback)
    {
        return values.GetValueOrDefault(name) switch
        {
            "1" => true,
            "0" => false,
            _ => fallback,
        };
    }

    public static string FromBool(bool value) => value ? "1" : "0";
}
