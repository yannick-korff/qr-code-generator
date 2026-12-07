using System.Diagnostics;

namespace QrGenerator.Core;

/// <summary>
/// The content of the QR code. All kinds keep their inputs,
/// so switching to another kind and back loses nothing.
/// </summary>
public sealed class QrContent
{
    public ContentType Type { get; set; } = ContentType.Link;

    public string Text { get; set; } = "";

    public WebLink Link { get; } = new();

    public WifiNetwork Wifi { get; } = new();

    public ContactCard Contact { get; } = new();

    public EmailMessage Email { get; } = new();

    public PhoneCall Phone { get; } = new();

    public SmsMessage Sms { get; } = new();

    public Location Location { get; } = new();

    public bool IsEmpty => Type switch
    {
        ContentType.Link => Link.IsEmpty,
        ContentType.Wifi => Wifi.IsEmpty,
        ContentType.Contact => Contact.IsEmpty,
        ContentType.Email => Email.IsEmpty,
        ContentType.Phone => Phone.IsEmpty,
        ContentType.Sms => Sms.IsEmpty,
        ContentType.Location => Location.IsEmpty,
        ContentType.Text => Text.Length == 0,
        _ => throw new UnreachableException(),
    };

    /// <summary>
    /// False if the inputs cannot be turned into a code. This only happens with a link, with coordinates
    /// or with additional lines of a contact.
    /// </summary>
    public bool IsValid => Type switch
    {
        ContentType.Link => Link.IsValid,
        ContentType.Location => Location.IsValid,
        ContentType.Contact => Contact.IsValid,
        _ => true,
    };

    /// <summary>
    /// The text that is stored in the QR code.
    /// </summary>
    public string ToPayload() => Type switch
    {
        ContentType.Link => Link.ToPayload(),
        ContentType.Wifi => Wifi.ToPayload(),
        ContentType.Contact => Contact.ToPayload(),
        ContentType.Email => Email.ToPayload(),
        ContentType.Phone => Phone.ToPayload(),
        ContentType.Sms => Sms.ToPayload(),
        ContentType.Location => Location.ToPayload(),
        ContentType.Text => Text,
        _ => throw new UnreachableException(),
    };
}
