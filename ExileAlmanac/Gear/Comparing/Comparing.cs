using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;

namespace ExileAlmanac.Gear.Comparing;

/// <summary>One stat on two items.</summary>
/// <param name="Stat">The line with <c>#</c> for each number.</param>
/// <param name="First">What the first item has, or empty.</param>
/// <param name="Second">What the second item has, or empty.</param>
/// <param name="Difference">How much more the second has; null when the line does not hold one amount.</param>
public record ComparedLine(string Stat, string First, string Second, double? Difference);

/// <summary>Two items side by side.</summary>
/// <param name="First">The name of the first.</param>
/// <param name="Second">The name of the second.</param>
/// <param name="Lines">Every stat either has.</param>
[ReadModel]
public record ItemComparison(string First, string Second, ComparedLine[] Lines)
{
    public ItemNumbers? FirstNumbers { get; init; }

    public ItemNumbers? SecondNumbers { get; init; }

    /// <summary>Compares two items in the notebook.</summary>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The comparison, again after every change.</returns>
    public static ISubject<ItemComparison> CompareItems(NotebookItemId first, NotebookItemId second, IReadModels models) =>
        models.Observe<NotebookItem>().Select(all =>
        {
            var items = all.ToArray();
            var one = items.FirstOrDefault(item => item.Id == first);
            var other = items.FirstOrDefault(item => item.Id == second);
            return new ItemComparison(
                one?.Item.Name ?? string.Empty, other?.Item.Name ?? string.Empty,
                ItemLines.Compare(ItemReading.Read(one?.Text ?? string.Empty), ItemReading.Read(other?.Text ?? string.Empty)))
            {
                FirstNumbers = ItemNumbers.Of(one?.Item),
                SecondNumbers = ItemNumbers.Of(other?.Item)
            };
        }).AsLiveQuery();
}

/// <summary>Puts the lines of two items next to each other.</summary>
public static partial class ItemLines
{
    /// <summary>Compares the lines of two items.</summary>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <returns>A line for every stat either has, in the order of the first item.</returns>
    public static ComparedLine[] Compare(ItemLine[] first, ItemLine[] second)
    {
        var ones = first.ToLookup(line => line.Stat);
        var others = second.ToLookup(line => line.Stat);
        return [.. first.Concat(second).Select(line => line.Stat).Distinct().Select(stat =>
            new ComparedLine(stat, Together(ones[stat]), Together(others[stat]), Amount(ones[stat], stat) is { } one && Amount(others[stat], stat) is { } other ? other - one : null))];
    }

    // One amount, or the middle of a range such as "Adds 10 to 20 Fire Damage" or "Physical Damage: 10-20".
    static double? Amount(IEnumerable<ItemLine> lines, string stat) =>
        Range().IsMatch(stat) || stat.Count(character => character == '#') == 1 ? lines.Sum(line => line.Numbers.Average()) : null;

    static string Together(IEnumerable<ItemLine> lines)
    {
        ItemLine[] same = [.. lines];
        if (same.Length < 2)
            return same.FirstOrDefault()?.Text ?? string.Empty;

        // The same modifier twice, say from the base and as a suffix, adds up; other repeated lines are shown as they are.
        var stat = same[0].Stat;
        if (stat.Count(character => character == '#') != 1)
            return string.Join("; ", same.Select(line => line.Text).Distinct());

        var sum = same.Sum(line => line.Numbers[0]);
        return stat.StartsWith("#% increased ", StringComparison.Ordinal) && sum < 0
            ? stat.Replace("#% increased", $"{Written(-sum)}% reduced", StringComparison.Ordinal)
            : stat.Replace("+#", (sum < 0 ? string.Empty : "+") + Written(sum), StringComparison.Ordinal).Replace("#", Written(sum), StringComparison.Ordinal);
    }

    static string Written(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    [GeneratedRegex("^(?:Adds # to # .*|[A-Z][A-Za-z ]+: #-#)$")]
    private static partial Regex Range();
}
