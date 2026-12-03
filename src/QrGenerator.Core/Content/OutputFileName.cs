using System.Diagnostics;
using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// The name of a saved file, after the kind of content and its main input, for example "wifi-Home"
/// or "contact-Erika-Mustermann". So several saved codes can be told apart without renaming them.
/// </summary>
public static class OutputFileName
{
    private const int MaximumLength = 60;

    /// <summary>
    /// The characters that Windows does not allow in file names.
    /// </summary>
    private static readonly char[] ForbiddenCharacters = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>
    /// The name without extension.
    /// </summary>
    public static string For(QrContent content)
    {
        string name = content.Type switch
        {
            ContentType.Wifi => "wifi-" + content.Wifi.Name,
            ContentType.Contact => "contact-" + content.Contact.DisplayName,
            ContentType.Email => "email-" + content.Email.Address,
            ContentType.Phone => "phone-" + PhoneNumber.Normalize(content.Phone.Number),
            ContentType.Sms => "sms-" + PhoneNumber.Normalize(content.Sms.Number),
            ContentType.Location => $"location-{content.Location.Latitude}-{content.Location.Longitude}",
            ContentType.Text => TextName(content.Text),
            _ => throw new UnreachableException(),
        };

        return Clean(name);
    }

    /// <summary>
    /// A link is named after its host, because the path is usually long and says little.
    /// </summary>
    private static string TextName(string text)
    {
        bool isLink = Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? link)
            && (link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps);

        return isLink ? "link-" + link!.Host : "text-" + text;
    }

    /// <summary>
    /// Removes the forbidden characters, replaces spaces and line breaks by a dash and shortens the name.
    /// </summary>
    private static string Clean(string name)
    {
        var allowed = new StringBuilder();

        foreach (char character in name)
        {
            // A line break is a control character as well, but it is kept here and becomes a dash below.
            bool isForbidden = ForbiddenCharacters.Contains(character)
                || (char.IsControl(character) && !char.IsWhiteSpace(character));

            if (!isForbidden)
            {
                allowed.Append(character);
            }
        }

        string[] words = allowed.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string result = string.Join('-', words);

        if (result.Length > MaximumLength)
        {
            // An emoji consists of two chars, which must not be separated.
            int length = char.IsHighSurrogate(result[MaximumLength - 1]) ? MaximumLength - 1 : MaximumLength;
            result = result[..length];
        }

        // Windows removes dots at the end of a file name, and a dash at the end looks cut off.
        return result.TrimEnd('.', '-');
    }
}
