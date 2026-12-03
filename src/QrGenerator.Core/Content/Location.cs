using System.Globalization;

namespace QrGenerator.Core;

/// <summary>
/// A place given by latitude and longitude. A phone that scans the code opens it in the maps app.
/// </summary>
/// <remarks>
/// The coordinates are kept as they were typed, so that a field that is being edited keeps its text.
/// Both a decimal point and a decimal comma are accepted.
/// </remarks>
public sealed class Location
{
    public string Latitude { get; set; } = "";

    public string Longitude { get; set; } = "";

    /// <summary>
    /// True as long as one of the two coordinates is missing. So the page asks for both,
    /// instead of reporting the first one as invalid while the second one is still being typed.
    /// </summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Latitude) || string.IsNullOrWhiteSpace(Longitude);

    public bool IsValid => TryReadCoordinates(out _, out _);

    /// <summary>
    /// A geo link, for example geo:52.5163,13.3777. Check <see cref="IsValid"/> first.
    /// </summary>
    public string ToPayload()
    {
        if (!TryReadCoordinates(out double latitude, out double longitude))
        {
            throw new InvalidOperationException($"The coordinates \"{Latitude}\" and \"{Longitude}\" are not valid.");
        }

        return "geo:" + FormatDegrees(latitude) + "," + FormatDegrees(longitude);
    }

    /// <summary>
    /// Seven decimals are about 1 cm on the ground. The fixed format also prevents the scientific notation
    /// like 1E-06, which .NET uses for very small numbers and which is not allowed in a geo link.
    /// </summary>
    private static string FormatDegrees(double degrees)
    {
        return degrees.ToString("0.#######", CultureInfo.InvariantCulture);
    }

    private bool TryReadCoordinates(out double latitude, out double longitude)
    {
        longitude = 0;

        return TryReadNumber(Latitude, out latitude) && latitude is >= -90 and <= 90
            && TryReadNumber(Longitude, out longitude) && longitude is >= -180 and <= 180;
    }

    private static bool TryReadNumber(string text, out double number)
    {
        string withDecimalPoint = text.Trim().Replace(',', '.');
        return double.TryParse(withDecimalPoint, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && double.IsFinite(number);
    }
}
