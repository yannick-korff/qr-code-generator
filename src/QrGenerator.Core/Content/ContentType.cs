namespace QrGenerator.Core;

/// <summary>
/// The kinds of content, in the order of the buttons on the page, from the general text to the specific kinds.
/// The page still starts with a link, see <see cref="QrContent.Type"/>.
/// </summary>
public enum ContentType
{
    Text,
    Link,
    Wifi,
    Contact,
    Email,
    Phone,
    Sms,
    Location,
}
