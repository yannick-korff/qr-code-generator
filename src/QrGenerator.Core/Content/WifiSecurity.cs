namespace QrGenerator.Core;

public enum WifiSecurity
{
    /// <summary>
    /// WPA, WPA2 and WPA3. They share one code in the QR code, the phone finds out the exact type itself.
    /// </summary>
    Wpa,
    Wep,
    None,
}
