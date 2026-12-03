namespace QrGenerator.Core;

/// <summary>
/// The kinds of content, in the order of the buttons on the page. A link comes first, because it is the most common QR code.
/// </summary>
public enum ContentType
{
    Link,
    Text,
    Wifi,
    Contact,
    Email,
    Phone,
    Sms,
    Location,
}
