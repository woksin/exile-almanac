using System.Globalization;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Builds.Comparing;

/// <summary>A change to a stat written on a replaced item.</summary>
/// <param name="Stat">The stat that moved.</param>
/// <param name="Difference">The difference between the two items.</param>
/// <param name="Percent">Whether the line gives a percentage.</param>
public record ItemStatChange(string Stat, decimal Difference, bool Percent);

static partial class ItemHighlights
{
    const string Amount = @"(?<value>[+-]?[0-9]{1,9}(?:\.[0-9]{1,4})?)";
    const string Defences = @"energy shield|armour|evasion(?: rating)?";
    const string Stats = Defences + @"|spirit|life|mana|(?:fire|cold|lightning|chaos) resistance|all elemental resistances|attack(?: and cast)? speed|cast speed";
    const string Tags = @"(?: \((?:rune|enchant|crafted|fractured|desecrated)\))*$";
    const RegexOptions IgnoreCase = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static ItemStatChange[] Between(string[] before, string[] after)
    {
        var was = Read(before);
        var now = Read(after);
        var keys = was.Keys.Union(now.Keys).ToArray();
        var totals = keys.Where(key => key.Property).Select(key => key.Stat).ToHashSet();
        var deltas = keys.Where(key => key.Property || !totals.Contains(key.Stat))
            .Select(key => new ItemStatChange(key.Stat, now.GetValueOrDefault(key) - was.GetValueOrDefault(key), key.Percent));
        // Prefer the item's finished properties, which already include its local modifiers.
        return [.. deltas.Where(change => change.Difference != 0)
            .OrderByDescending(change => totals.Contains(change.Stat)).ThenByDescending(change => Math.Abs(change.Difference)).Take(3)];
    }

    static Dictionary<(string Stat, bool Percent, bool Property), decimal> Read(string[] lines)
    {
        var values = new Dictionary<(string Stat, bool Percent, bool Property), decimal>();
        foreach (var line in lines)
        {
            var property = Property().Match(line);
            var match = property.Success ? property : Modifier().Match(line);
            if (!match.Success)
                continue;

            var stat = match.Groups["stat"].Value.ToLowerInvariant();
            if (stat == "evasion rating")
                stat = "evasion";
            var key = (stat, match.Groups["percent"].Success, property.Success);
            var value = decimal.Parse(match.Groups["value"].ValueSpan, CultureInfo.InvariantCulture);
            values[key] = values.GetValueOrDefault(key) + (match.Groups["reduced"].Success ? -value : value);
        }
        return values;
    }

    [GeneratedRegex("^(?<stat>" + Defences + "|spirit|life|mana): " + Amount + Tags, IgnoreCase)]
    private static partial Regex Property();

    // A conditional or composite line is still in the detail, but is not a standalone stat total.
    [GeneratedRegex("^" + Amount + "(?<percent>%)? (?:to (?:maximum )?|increased |(?<reduced>reduced ))(?<stat>" + Stats + ")" + Tags, IgnoreCase)]
    private static partial Regex Modifier();
}
