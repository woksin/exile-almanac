using System.Globalization;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Builds;

/// <summary>Resolves a written item roll without Path of Building's modifier database.</summary>
static partial class PobRoll
{
    // PoB-PoE2, src/Modules/ItemTools.lua (MIT), applyRange: the tag is the position within each written range.
    public static string Apply(string text, string? position, string? corruptedRange)
    {
        var scalar = TryNumber(corruptedRange, out var factor) ? factor : 1m;
        if (!Range().IsMatch(text))
            return scalar == 1m ? text : Fixed().Replace(text, match => ScaleFixed(match, scalar), 1);

        var roll = TryNumber(position, out var fraction) ? fraction : 0.5m;
        return Range().Replace(text, match => Resolve(match, roll, scalar));
    }

    static string Resolve(Match match, decimal roll, decimal scalar)
    {
        var min = match.Groups["min"].Value;
        var max = match.Groups["max"].Value;
        if (!TryNumber(min, out var low) || !TryNumber(max, out var high))
            return match.Value;
        var value = low + roll * (high - low);
        var sign = match.Groups["sign"].Value;
        if (sign == "-")
            value = -value;
        return Display(match, value * scalar, min.Contains('.') || max.Contains('.'));
    }

    static string ScaleFixed(Match match, decimal scalar)
    {
        var number = match.Groups["number"].Value;
        return TryNumber(number, out var value) ? Display(match, value * scalar, number.Contains('.')) : match.Value;
    }

    static string Display(Match match, decimal value, bool fractional)
    {
        var rounded = Math.Round(value, fractional ? 1 : 0, MidpointRounding.AwayFromZero);
        var suffix = match.Groups["increase"].Value;
        var plus = rounded >= 0 && match.Groups["sign"].Value == "+" ? "+" : string.Empty;
        if (rounded < 0 && suffix.Length > 0)
        {
            rounded = -rounded;
            suffix = suffix.Replace("increased", "reduced", StringComparison.Ordinal);
        }
        return plus + rounded.ToString(fractional ? "0.0" : "0", CultureInfo.InvariantCulture) + suffix;
    }

    // Keep arithmetic within decimal even for hand-written codes: products involve at most three parsed values.
    static bool TryNumber(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && Math.Abs(value) <= 1_000_000_000m;

    [GeneratedRegex(@"(?<sign>[+-]?)\((?<min>[+-]?[0-9]+(?:\.[0-9]*)?)-(?<max>[+-]?[0-9]+(?:\.[0-9]*)?)\)(?<increase>%? increased\b)?")]
    private static partial Regex Range();

    [GeneratedRegex(@"(?<sign>\+?)(?<number>-?[0-9]+(?:\.[0-9]*)?)(?<increase>%? increased\b)?")]
    private static partial Regex Fixed();
}
