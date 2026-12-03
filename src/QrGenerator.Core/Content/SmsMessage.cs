namespace QrGenerator.Core;

/// <summary>
/// An SMS with number and text. A phone that scans the code opens a new message in the messaging app.
/// </summary>
/// <remarks>
/// The text follows the format SMSTO:number:text, which all common phones read.
/// The text may contain further colons, because only the first two separate the fields.
/// </remarks>
public sealed class SmsMessage
{
    public string Number { get; set; } = "";

    public string Message { get; set; } = "";

    public bool IsEmpty => PhoneNumber.Normalize(Number).Length == 0;

    public string ToPayload() => $"SMSTO:{PhoneNumber.Normalize(Number)}:{Message.Trim()}";
}
