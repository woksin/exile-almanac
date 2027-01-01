using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>Released equipment and the ordinary affixes in the bundled RePoE snapshot.</summary>
internal sealed partial class ModifierCatalog
{
    internal static ModifierCatalog Current { get; } = new();

    readonly Entry[] _entries;
    readonly Base[] _bases;

    ModifierCatalog()
    {
        using var file = typeof(ModifierCatalog).Assembly.GetManifestResourceStream("ExileAlmanac.Workbench.Modifiers.Data.modifiers.json")!;
        using var data = JsonDocument.Parse(file);
        Date = data.RootElement.GetProperty("date").GetString()!;
        _entries = [.. data.RootElement.GetProperty("modifiers").EnumerateArray().Select(ReadEntry)];
        _bases = [.. data.RootElement.GetProperty("bases").EnumerateArray().Select((row, index) =>
            new Base(new(index + 1, row[0].GetString()!, row[1].GetString()!), Strings(row[2]).ToHashSet(StringComparer.Ordinal)))];
        Choices = [.. _bases.Select(one => one.Choice).DistinctBy(one => (one.ItemClass, one.Name))
            .OrderBy(one => one.ItemClass, StringComparer.Ordinal).ThenBy(one => one.Name, StringComparer.Ordinal)];
    }

    internal string Date { get; }
    internal ModifierBase[] Choices { get; }

    internal Base? Find(int id) => id > 0 && id <= _bases.Length ? _bases[id - 1] : null;

    internal Base? Find(ItemText item)
    {
        var name = item.Base.Length == 0 ? item.Name : item.Base;
        var candidates = _bases.Where(one => SameClass(item.Class, one.Choice.ItemClass)).ToArray();
        var names = candidates.Where(one => name.Equals(one.Choice.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (names.Length == 0 && item is { Rarity: "Magic", Base.Length: 0 })
        {
            // A magic item can have its affix names on either side of the base name.
            names = [.. candidates.Where(one => $" {name} ".Contains($" {one.Choice.Name} ", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(one => one.Choice.Name.Length)];
            names = [.. names.TakeWhile(one => one.Choice.Name.Length == names[0].Choice.Name.Length)];
        }
        if (names.Length <= 1)
            return names.FirstOrDefault();

        // Some released bases have several underlying records. Only use the name if they give the same pool.
        var first = _entries.Where(entry => Spawns(entry, names[0])).ToArray();
        return names.Skip(1).All(one => first.SequenceEqual(_entries.Where(entry => Spawns(entry, one)))) ? names[0] : null;
    }

    internal Tier[] For(Base item) => [.. _entries.Where(entry => Spawns(entry, item))
        .GroupBy(entry => (entry.Side, entry.Family))
        .SelectMany(family =>
        {
            var levels = family.Select(entry => entry.Level).Distinct().OrderDescending().ToArray();
            return family.OrderByDescending(entry => entry.Level)
                .Select(entry => new Tier(entry, Array.IndexOf(levels, entry.Level) + 1, levels.Length));
        })];

    // RePoE's ordered spawn_weights: a matching zero blocks later tags, including default.
    static bool Spawns(Entry entry, Base item) => entry.Weights.FirstOrDefault(weight => item.Tags.Contains(weight.Tag)).Allowed;

    static bool SameClass(string copied, string catalog) => copied.Equals(catalog, StringComparison.OrdinalIgnoreCase) ||
        (copied, catalog) is ("Shields", "Tower Shields" or "Crest Shields" or "Targes") or ("Warstaves", "Quarterstaves") or ("Focuses", "Foci");

    static Entry ReadEntry(JsonElement row)
    {
        var groups = Strings(row[1]);
        var text = DisplayRange().Replace(row[3].GetString()!, LowestFirst); // A reduction is written as (60-56)% in the data.
        var low = ItemReading.ReadSection(DisplayRange().Replace(text, "$1").Split('\n')).ToArray();
        var high = ItemReading.ReadSection(DisplayRange().Replace(text, "$2").Split('\n')).ToArray();
        var words = string.Join('\n', low.Select(line => line.Stat));
        return new(row[0].GetString()!, groups, row[2].GetString()!, text, row[4].GetInt32(),
            $"{string.Join('|', groups)}:{words}", [.. low.Zip(high, (a, b) => new Template(a.Stat,
                [.. a.Numbers.Zip(b.Numbers, (x, y) => new Interval(Math.Min(x, y), Math.Max(x, y)))]))],
            [.. row[6].EnumerateArray().Select(weight => (weight[0].GetString()!, weight[1].GetInt32() > 0))]);
    }

    static string LowestFirst(Match range) =>
        double.Parse(range.Groups[1].Value, CultureInfo.InvariantCulture) <= double.Parse(range.Groups[2].Value, CultureInfo.InvariantCulture)
            ? range.Value : $"({range.Groups[2].Value}-{range.Groups[1].Value})";

    static string[] Strings(JsonElement array) => [.. array.EnumerateArray().Select(element => element.GetString()!)];

    [GeneratedRegex(@"\((-?\d+(?:\.\d+)?)-(-?\d+(?:\.\d+)?)\)", RegexOptions.CultureInvariant)]
    private static partial Regex DisplayRange();

    internal sealed record Base(ModifierBase Choice, HashSet<string> Tags);
    internal sealed record Entry(string Name, string[] Groups, string Side, string Text, int Level, string Family, Template[] Lines, (string Tag, bool Allowed)[] Weights);
    internal sealed record Tier(Entry Entry, int Number, int Count);
    internal sealed record Template(string Stat, Interval[] Ranges);

    internal readonly record struct Interval(double Low, double High)
    {
        const double Margin = 1e-7;

        internal bool Includes(double value) => value >= Low - Margin && value <= High + Margin;
        internal Interval Plus(Interval other) => new(Low + other.Low, High + other.High);
        internal string Words => Low == High ? Format(Low) : $"{Format(Low)} to {Format(High)}";

        static string Format(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
