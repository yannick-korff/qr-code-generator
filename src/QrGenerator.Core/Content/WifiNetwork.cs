using System.Diagnostics;
using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// The access data of a wireless network. A phone that scans the code offers to join the network.
/// </summary>
/// <remarks>
/// The text follows the format of the ZXing project, which all common phones read,
/// for example WIFI:T:WPA;S:Home;P:secret;;
/// </remarks>
public sealed class WifiNetwork
{
    public string Name { get; set; } = "";

    public string Password { get; set; } = "";

    public WifiSecurity Security { get; set; } = WifiSecurity.Wpa;

    public bool IsHidden { get; set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Name);

    public bool HasPassword => Security != WifiSecurity.None && Password.Length > 0;

    public string ToPayload()
    {
        var payload = new StringBuilder("WIFI:");
        payload.Append("T:").Append(SecurityCode).Append(';');
        payload.Append("S:").Append(Escape(Name)).Append(';');

        if (HasPassword)
        {
            payload.Append("P:").Append(Escape(Password)).Append(';');
        }

        if (IsHidden)
        {
            payload.Append("H:true;");
        }

        payload.Append(';');
        return payload.ToString();
    }

    private string SecurityCode => Security switch
    {
        WifiSecurity.Wpa => "WPA",
        WifiSecurity.Wep => "WEP",
        WifiSecurity.None => "nopass",
        _ => throw new UnreachableException(),
    };

    /// <summary>
    /// The name and the password may contain the characters that separate the fields.
    /// The format therefore puts a backslash in front of them.
    /// </summary>
    /// <remarks>
    /// The format also allows quotes around a name like CAFE1234, which some readers take as a hexadecimal number.
    /// They are not used, because different phones read them differently.
    /// </remarks>
    private static string Escape(string text)
    {
        var escaped = new StringBuilder();

        foreach (char character in text)
        {
            if (character is '\\' or ';' or ',' or ':' or '"')
            {
                escaped.Append('\\');
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }
}
