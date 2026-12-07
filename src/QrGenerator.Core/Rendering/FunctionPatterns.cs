namespace QrGenerator.Core;

/// <summary>
/// The modules that a scanner needs to find and read the code: the finder patterns with their separators,
/// the format information, the timing patterns, the alignment patterns and, from version 7, the version information
/// (ISO/IEC 18004, section 6.3). They hold no data, so the error correction cannot restore them.
/// </summary>
/// <remarks>
/// A logo border never clears them. An alignment pattern can lie under the logo itself, as before.
/// </remarks>
public static class FunctionPatterns
{
    /// <summary>
    /// The finder pattern with its separator and the format information next to it: 9 modules from the corner.
    /// </summary>
    private const int FinderCorner = 9;

    private const int TimingLine = 6;

    /// <summary>
    /// The function patterns of each version, calculated on first use. The logo border asks for thousands of modules
    /// at a time, and calculating the alignment patterns for each of them made the page slow.
    /// </summary>
    private static readonly bool[,]?[] PatternsByVersion = new bool[,]?[41];

    public static bool Contains(QrSymbol symbol, int column, int row)
    {
        return Contains(symbol.Version, column, row);
    }

    /// <summary>
    /// Whether the module of a symbol of the given version belongs to a function pattern.
    /// </summary>
    public static bool Contains(int version, int column, int row)
    {
        return Patterns(version)[row, column];
    }

    private static bool[,] Patterns(int version)
    {
        if (version is < 1 or > 40)
        {
            throw new ArgumentOutOfRangeException(nameof(version), version, "The version must be from 1 to 40.");
        }

        bool[,]? patterns = PatternsByVersion[version];

        if (patterns is null)
        {
            int size = version * 4 + 17;
            patterns = new bool[size, size];

            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    patterns[row, column] = IsFunctionModule(version, column, row);
                }
            }

            PatternsByVersion[version] = patterns;
        }

        return patterns;
    }

    private static bool IsFunctionModule(int version, int column, int row)
    {
        int size = version * 4 + 17;

        bool isFinder = (row < FinderCorner && column < FinderCorner)
            || (row < FinderCorner && column >= size - 8)
            || (row >= size - 8 && column < FinderCorner);

        if (isFinder || row == TimingLine || column == TimingLine)
        {
            return true;
        }

        if (version >= 7 && IsVersionInformation(size, column, row))
        {
            return true;
        }

        return IsAlignmentPattern(version, column, row);
    }

    /// <summary>
    /// The rows and columns of the centers of the alignment patterns, after the table in Annex E of ISO/IEC 18004.
    /// Version 1 has none. The calculation is the one of Project Nayuki's QR Code generator, which matches the table.
    /// </summary>
    public static IReadOnlyList<int> AlignmentCenters(int version)
    {
        if (version is < 1 or > 40)
        {
            throw new ArgumentOutOfRangeException(nameof(version), version, "The version must be from 1 to 40.");
        }

        if (version == 1)
        {
            return [];
        }

        int count = version / 7 + 2;
        int size = version * 4 + 17;
        int step = version == 32 ? 26 : (version * 4 + count * 2 + 1) / (count * 2 - 2) * 2;

        var centers = new List<int> { 6 };

        for (int position = size - 7; centers.Count < count; position -= step)
        {
            centers.Insert(1, position);
        }

        return centers;
    }

    /// <summary>
    /// The two blocks of 6 × 3 modules next to the finder patterns at the top right and at the bottom left.
    /// </summary>
    private static bool IsVersionInformation(int size, int column, int row)
    {
        bool isTopRight = row < 6 && column >= size - 11 && column < size - 8;
        bool isBottomLeft = column < 6 && row >= size - 11 && row < size - 8;
        return isTopRight || isBottomLeft;
    }

    /// <summary>
    /// The 5 × 5 patterns at every pair of centers, except the three that would overlap a finder pattern.
    /// </summary>
    private static bool IsAlignmentPattern(int version, int column, int row)
    {
        IReadOnlyList<int> centers = AlignmentCenters(version);
        int last = centers.Count - 1;

        for (int i = 0; i < centers.Count; i++)
        {
            for (int j = 0; j < centers.Count; j++)
            {
                bool overlapsFinder = (i == 0 && j == 0) || (i == 0 && j == last) || (i == last && j == 0);

                if (!overlapsFinder && Math.Abs(row - centers[i]) <= 2 && Math.Abs(column - centers[j]) <= 2)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
