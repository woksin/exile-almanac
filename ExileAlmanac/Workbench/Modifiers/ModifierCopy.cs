using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;
using static ExileAlmanac.Workbench.Modifiers.ModifierCatalog;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>Preserves the grouping and ranges of a detailed copy without guessing them from a plain copy.</summary>
internal static partial class ModifierCopy
{
    internal static Copied[] Read(string text, ItemText item)
    {
        var sections = ItemText.Sections(text);
        var body = sections[0].Contains(item.Name) ? 1 : 2;
        var index = 0;
        var lines = new List<Copied>();
        var group = 0;
        foreach (var section in sections.Skip(body))
        {
            var header = string.Empty;
            foreach (var raw in section)
            {
                if (raw.StartsWith('{') && raw.EndsWith('}'))
                {
                    header = raw;
                    group++;
                    continue;
                }
                var line = ItemReading.ReadSection(header.Length == 0 ? [raw] : [header, raw]).Single();
                if (line.Text.StartsWith("Note:", StringComparison.Ordinal))
                    continue;
                if (line.Kind is ItemLineKind.Prefix or ItemLineKind.Suffix or ItemLineKind.Modifier ||
                    line.Kind == ItemLineKind.Text && !IsNotice(line.Text))
                {
                    lines.Add(new(index, header.Length == 0 ? -1 : group, line, RangesOf(raw, line)));
                }
                index++;
            }
        }
        return [.. lines];
    }

    static bool IsNotice(string text) => text is "Corrupted" or "Mirrored" or "Split" or "Fractured" or "Desecrated" or "Crafted" or "Synthesised" ||
        text.StartsWith("Unidentified", StringComparison.Ordinal) || text.StartsWith("Place ", StringComparison.Ordinal) ||
        text.StartsWith("Right click ", StringComparison.Ordinal) || text.StartsWith("Shift click ", StringComparison.Ordinal);

    static Interval?[] RangesOf(string raw, ItemLine line)
    {
        var fields = CopiedNumber().Matches(raw);
        if (fields.Count != line.Numbers.Length)
            return new Interval?[line.Numbers.Length];
        var ranges = new Interval?[fields.Count];
        for (var index = 0; index < fields.Count; index++)
        {
            var field = fields[index];
            if (!field.Groups[1].Success || !Double(field.Groups[1].Value, out var low) || !Double(field.Groups[2].Value, out var high))
                continue;
            if (index == 0 && line.Text.Contains("% reduced ", StringComparison.Ordinal) && line.Stat.StartsWith("#% increased ", StringComparison.Ordinal))
                (low, high) = (-low, -high);
            ranges[index] = new(Math.Min(low, high), Math.Max(low, high));
        }
        return ranges;
    }

    static bool Double(string text, out double value) => double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    [GeneratedRegex(@"\d+(?:[.,'’\u00a0\u202f]\d+)*(?:\((-?\d[\d.,]*)-(-?\d[\d.,]*)\))?", RegexOptions.CultureInvariant)]
    private static partial Regex CopiedNumber();

    internal sealed record Copied(int Index, int Group, ItemLine Line, Interval?[] Ranges);
}
