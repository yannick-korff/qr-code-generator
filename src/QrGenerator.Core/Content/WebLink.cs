namespace QrGenerator.Core;

/// <summary>
/// A web address. A phone that scans the code opens it in the browser.
/// </summary>
public sealed class WebLink
{
    private const string DefaultScheme = "https://";

    public string Address { get; set; } = "";

    public bool IsEmpty => string.IsNullOrWhiteSpace(Address);

    /// <summary>
    /// False if the address cannot be opened, for example because it contains a space.
    /// </summary>
    public bool IsValid => Uri.TryCreate(FullAddress, UriKind.Absolute, out Uri? link) && link.Host.Length > 0;

    /// <summary>
    /// The address with https:// in front, if the user left it out. Without it, phones would show
    /// "example.com" as text instead of opening it. An address with its own scheme, like http://, is kept.
    /// </summary>
    /// <remarks>
    /// A space in the path is written as %20, because some phones end the address at the first space.
    /// </remarks>
    public string FullAddress
    {
        get
        {
            string address = Address.Trim().Replace(" ", "%20");
            return address.Contains("://") ? address : DefaultScheme + address;
        }
    }

    public string ToPayload() => FullAddress;
}
