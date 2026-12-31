using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Reading;

/// <summary>What a line on an item is, as far as the copied text tells.</summary>
public enum ItemLineKind
{
    Unknown = 0,
    Property = 1,
    Implicit = 2,
    Enchant = 3,
    Rune = 4,
    Prefix = 5,
    Suffix = 6,
    Unique = 7,

    /// <summary>A modifier copied without its details, so it could be a prefix or a suffix.</summary>
    Modifier = 8,

    /// <summary>Anything else, kept as the game wrote it.</summary>
    Text = 9
}

/// <summary>One line of an item.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Text">The line without roll ranges and markers.</param>
/// <param name="Stat">The line with <c>#</c> for each number, the same for every roll of the same modifier.</param>
/// <param name="Numbers">The numbers, in order; a reduction counts as a negative increase.</param>
/// <param name="Modifier">The modifier's name, or empty when it was not copied.</param>
/// <param name="Tier">The modifier's tier, or 0 when it was not copied.</param>
/// <param name="Roll">What it could have rolled, or empty when that was not copied.</param>
/// <param name="Marks">Markers such as <c>fractured</c>, separated by commas.</param>
public record ItemLine(ItemLineKind Kind, string Text, string Stat, double[] Numbers, string Modifier, int Tier, string Roll, string Marks);

/// <summary>
/// Reads the lines of a copied item, with or without the details Ctrl+Alt+C adds. A line it does not understand is kept as text.
/// </summary>
public static partial class ItemReading
{
    /// <summary>Reads every line below the item's name.</summary>
    /// <param name="text">The copied item.</param>
    /// <returns>The lines in order.</returns>
    public static ItemLine[] Read(string text)
    {
        if (ItemText.Parse(text) is not { } item)
            return [];

        var sections = ItemText.Sections(text);
        var body = sections[0].Contains(item.Name) ? 1 : 2;
        return [.. sections.Skip(body).SelectMany(ReadSection).Where(line => !line.Text.StartsWith("Note:", StringComparison.Ordinal))];
    }

    /// <summary>
    /// What stays the same on an item however it was copied and whoever looks at it: names, item level and modifiers. Runes,
    /// quality and requirements are left out because they change on the same item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The text to compare, or null for an item with nothing to know it by, such as currency.</returns>
    public static string? Fingerprint(ItemText item)
    {
        // Every unidentified item of the same base reads the same.
        if (item.Lines.Any(IsUnidentified))
            return null;

        string[] lines = [.. ReadSection(item.Lines).Where(line => line.Kind is not (ItemLineKind.Property or ItemLineKind.Rune or ItemLineKind.Enchant))
            .Select(line => line.Text).Order(StringComparer.Ordinal)];
        return item.Rarity == "Currency" || !lines.Any(line => line.Any(char.IsDigit))
            ? null
            : string.Join('\n', [item.Name, item.Base, item.Level.ToString(CultureInfo.InvariantCulture), .. lines]);
    }

    internal static IEnumerable<ItemLine> ReadSection(string[] section)
    {
        var header = Match.Empty;
        foreach (var line in section)
        {
            // Anything in braces describes the lines below it, also when the wording is new.
            if (line.StartsWith('{') && line.EndsWith('}'))
                header = Header().Match(line);
            else
                yield return ReadLine(line, header);
        }
    }

    static ItemLine ReadLine(string line, Match header)
    {
        var marks = header.Groups["marks"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(mark => mark.ToLowerInvariant()).ToList();
        var plain = Changed().Replace(line, string.Empty).Replace(" — Unscalable Value", string.Empty, StringComparison.Ordinal);
        for (var mark = Mark().Match(plain); mark.Success; mark = Mark().Match(plain))
        {
            marks.Add(mark.Groups[1].Value);
            plain = plain[..mark.Index];
        }

        var roll = Range().Match(plain);
        plain = Range().Replace(plain, string.Empty);
        var numbers = new List<double>();
        var stat = Number().Replace(plain, match =>
        {
            numbers.Add(Parse(match.Value));
            return match.Value[0] is '+' or '-' ? "+#" : "#";
        });
        if (stat.StartsWith("#% reduced ", StringComparison.Ordinal))
        {
            stat = string.Concat("#% increased ", stat.AsSpan("#% reduced ".Length));
            numbers[0] = -numbers[0];
        }

        return new(
            KindOf(plain, header, marks), plain, stat, [.. numbers], header.Groups["name"].Value,
            int.TryParse(header.Groups["tier"].Value, CultureInfo.InvariantCulture, out var tier) ? tier : 0,
            roll.Success ? $"{roll.Groups[1].Value} to {roll.Groups[2].Value}" : string.Empty,
            string.Join(", ", marks.Where(mark => mark is not ("implicit" or "enchant" or "rune")).Distinct()));
    }

    internal static bool IsUnidentified(string line) => line.StartsWith("Unidentified", StringComparison.Ordinal);

    static ItemLineKind KindOf(string line, Match header, List<string> marks) =>
        marks.Contains("rune") ? ItemLineKind.Rune :
        marks.Contains("enchant") ? ItemLineKind.Enchant :
        marks.Contains("implicit") ? ItemLineKind.Implicit :
        IsUnidentified(line) ? ItemLineKind.Text :
        header.Success ? Enum.TryParse<ItemLineKind>(header.Groups["kind"].Value, out var kind) ? kind : ItemLineKind.Modifier :
        Property().IsMatch(line) ? ItemLineKind.Property :
        line.Any(char.IsDigit) ? ItemLineKind.Modifier : ItemLineKind.Text;

    // The game groups thousands with the system's separator, and none of its decimals has three digits.
    static double Parse(string number) =>
        double.TryParse(Thousands().Replace(number, string.Empty).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;

    [GeneratedRegex("""^\{\s*(?<marks>(?:(?:Fractured|Desecrated|Crafted) )*)(?:(?<kind>Implicit|Prefix|Suffix|Unique) )?.*?Modifier(?: "(?<name>[^"]*)")?(?: \(Tier: (?<tier>\d+)\))?""")]
    private static partial Regex Header();

    [GeneratedRegex(@" \((?:augmented|unmet)\)")]
    private static partial Regex Changed();

    [GeneratedRegex(@"\s+\(([a-z]+)\)$")]
    private static partial Regex Mark();

    [GeneratedRegex(@"(?<=\d)\((-?\d[\d.,]*)-(-?\d[\d.,]*)\)")]
    private static partial Regex Range();

    [GeneratedRegex(@"(?:(?<![\w)])[+-])?\d+(?:[.,'’\u00a0\u202f]\d+)*")]
    private static partial Regex Number();

    [GeneratedRegex(@"['’\u00a0\u202f]|[.,](?=\d{3}(?!\d))")]
    private static partial Regex Thousands();

    [GeneratedRegex("^[A-Z][A-Za-z' ]+:(?: |$)")]
    private static partial Regex Property();
}
