namespace QrGenerator.Core;

public enum ColorWarning
{
    None,

    /// <summary>The colors are too similar for many scanners.</summary>
    LowContrast,

    /// <summary>The modules are lighter than the background, which many scanners cannot read.</summary>
    Inverted,
}
