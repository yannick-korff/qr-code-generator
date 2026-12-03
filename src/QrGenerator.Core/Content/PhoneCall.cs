namespace QrGenerator.Core;

/// <summary>
/// A phone number. A phone that scans the code offers to call it.
/// </summary>
public sealed class PhoneCall
{
    public string Number { get; set; } = "";

    public bool IsEmpty => PhoneNumber.Normalize(Number).Length == 0;

    public string ToPayload() => "tel:" + PhoneNumber.Normalize(Number);
}
