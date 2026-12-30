using System.Globalization;

namespace UniGetUI.PackageEngine.Managers.WingetManager;

internal static class WinGetVersion
{
    // WinGet's Version splits on dots, then compares each part's leading integer before its
    // remaining text. In particular, 7+12 has integer 7, not 712. A nonempty suffix sorts
    // below an empty suffix and is compared as text, not as SemVer build metadata.
    // Keep the existing comparison for versions outside this numeric, plus-suffixed case.
    internal static int? CompareWithPlus(string a, string b)
    {
        if (
            (!a.Contains('+') && !b.Contains('+'))
            || !TrySplit(a, out var partsA)
            || !TrySplit(b, out var partsB)
        )
            return null;

        for (int i = 0; i < Math.Max(partsA.Length, partsB.Length); i++)
        {
            var (numberA, suffixA) = ParsePart(i < partsA.Length ? partsA[i] : "");
            var (numberB, suffixB) = ParsePart(i < partsB.Length ? partsB[i] : "");
            int comparison = numberA.CompareTo(numberB);
            if (comparison != 0)
                return comparison;

            if (suffixA.Length == 0 && suffixB.Length != 0)
                return 1;
            if (suffixA.Length != 0 && suffixB.Length == 0)
                return -1;

            comparison = StringComparer.OrdinalIgnoreCase.Compare(suffixA, suffixB);
            if (comparison != 0)
                return comparison;
        }

        return 0;
    }

    private static bool TrySplit(string version, out string[] parts)
    {
        version = version.Trim();
        int firstDigit = 0;
        while (
            firstDigit < version.Length && version[firstDigit] != '.' && !char.IsAsciiDigit(version[firstDigit])
        )
            firstDigit++;

        // WinGet trims a prefix before the first digit, provided that digit precedes any dot.
        // Leave named versions (e.g. Unknown or Latest) to the existing comparison.
        if (firstDigit == version.Length || version[firstDigit] == '.')
        {
            parts = [];
            return false;
        }

        parts = version[firstDigit..].Split('.');
        return true;
    }

    private static (ulong Number, string Suffix) ParsePart(string part)
    {
        part = part.Trim();
        int digits = 0;
        while (digits < part.Length && char.IsAsciiDigit(part[digits]))
            digits++;

        if (
            ulong.TryParse(part.AsSpan(0, digits), NumberStyles.None, CultureInfo.InvariantCulture, out ulong number)
        )
            return (number, part[digits..]);

        // WinGet treats a nonnumeric or overflowing part as text with an integer of zero.
        return (0, part);
    }
}
