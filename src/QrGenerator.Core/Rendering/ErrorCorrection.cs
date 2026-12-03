namespace QrGenerator.Core;

/// <summary>
/// The four levels of error correction of a QR code. A higher level makes the code larger,
/// but it can still be read when a part of it is dirty or covered.
/// </summary>
/// <remarks>
/// The values rise with the level, so levels can be compared and counted down, see <see cref="QrSymbol"/>.
/// </remarks>
public enum ErrorCorrection
{
    /// <summary>About 7 % of the code can be restored.</summary>
    L = 0,

    /// <summary>About 15 % of the code can be restored.</summary>
    M = 1,

    /// <summary>About 25 % of the code can be restored.</summary>
    Q = 2,

    /// <summary>About 30 % of the code can be restored.</summary>
    H = 3,
}
