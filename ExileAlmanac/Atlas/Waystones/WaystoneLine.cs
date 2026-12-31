using System.Globalization;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Atlas.Waystones;

/// <summary>One property or modifier of a waystone.</summary>
/// <param name="Text">The line as shown, without the ranges and remarks the game adds.</param>
/// <param name="Pattern">The line with every number written as #, so a rule made from it holds whatever was rolled.</param>
/// <param name="Value">The first number in the line, if it has one.</param>
public partial record WaystoneLine(string Text, string Pattern, double? Value)
{
    /// <summary>Reads a line.</summary>
    /// <param name="line">The copied line.</param>
    /// <returns>The line without what the game adds around it.</returns>
    public static WaystoneLine Read(string line)
    {
        var text = Remark().Replace(RolledRange().Replace(line, string.Empty), string.Empty).Trim();
        var number = Number().Match(text);
        return new(text, PatternOf(text), number.Success ? double.Parse(number.Value.Replace(',', '.'), CultureInfo.InvariantCulture) : null);
    }

    /// <summary>Writes a text with # for every number.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The pattern, with single spaces.</returns>
    public static string PatternOf(string text) => NumberOrMark().Replace(Spaces().Replace(text.Trim(), " "), "#");

    // With advanced descriptions on, the game writes what could have been rolled after the number: 25(20-25)%.
    [GeneratedRegex(@"(?<=\d)\(-?\d+(?:[.,]\d+)?[-\u2013]-?\d+(?:[.,]\d+)?\)")]
    private static partial Regex RolledRange();

    // (augmented), (implicit), (enchant) and the like.
    [GeneratedRegex(@"(?:\s+\([a-z ]+\)|\s+\u2014 Unscalable Value)+$")]
    private static partial Regex Remark();

    // A sign belongs to the number, but not the dash of a range such as 5-10.
    // A # the player typed for a number counts too, so +#% is the same as #%.
    [GeneratedRegex(@"(?:(?<![\w)%])[-+])?(?:\d+(?:[.,]\d+)?|#)")]
    private static partial Regex NumberOrMark();

    // The same, for lines from the game.
    [GeneratedRegex(@"(?:(?<![\w)%])[-+])?\d+(?:[.,]\d+)?")]
    private static partial Regex Number();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
