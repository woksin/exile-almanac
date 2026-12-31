using System.Collections.Frozen;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Builds.Playing;

static partial class PlannerCatalog
{
    static readonly FrozenDictionary<int, string[]> _passives = Load<int, string[]>("passives").ToFrozenDictionary();
    static readonly FrozenDictionary<string, string> _gems = Load<string, string>("gems").ToFrozenDictionary(StringComparer.Ordinal);
    static readonly FrozenDictionary<string, string> _ascendancies = _passives.Values
        .Where(row => row[2] == "ascendancy" && row[1].Length > 0 && AscendancyStart().IsMatch(row[0]))
        .ToFrozenDictionary(row => row[1], row => AscendancyStart().Match(row[0]).Groups[1].Value, StringComparer.Ordinal);

    // These IDs are listed in the official Build Planner example. Don't guess unlisted slot IDs.
    static readonly FrozenDictionary<string, string> _inventory = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Weapon 1"] = "Weapon1", ["Body Armour"] = "BodyArmour1", ["Boots"] = "Boots1", ["Helmet"] = "Helm1",
        ["Gloves"] = "Gloves1", ["Belt"] = "Belt1", ["Ring 1"] = "Ring1", ["Ring 2"] = "Ring2", ["Amulet"] = "Amulet1"
    }.ToFrozenDictionary(StringComparer.Ordinal);

    internal static string? Passive(int number) => _passives.GetValueOrDefault(number)?[0];
    internal static IEnumerable<(int Number, string Id, string Name)> Passives => _passives.Select(passive => (passive.Key, passive.Value[0], passive.Value[1]));
    internal static bool IsNotable(int number) => _passives.GetValueOrDefault(number)?[2] == "notable";
    internal static string? GemKind(string? id) => id is null ? null : _gems.GetValueOrDefault(id);
    internal static string? Inventory(string slot) => _inventory.GetValueOrDefault(slot);
    internal static string? Ascendancy(string name) => _ascendancies.GetValueOrDefault(name);
    internal static string? Owner(string passive) => AscendancyPassive().Match(passive) is { Success: true } match ? match.Groups[1].Value : null;

    static Dictionary<TKey, TValue> Load<TKey, TValue>(string name) where TKey : notnull
    {
        using var stream = typeof(PlannerCatalog).Assembly.GetManifestResourceStream($"ExileAlmanac.Builds.Data.{name}.json")!;
        return JsonSerializer.Deserialize<Dictionary<TKey, TValue>>(stream)!;
    }

    [GeneratedRegex(@"^Ascendancy([A-Za-z]+[0-9]+)")]
    private static partial Regex AscendancyPassive();

    [GeneratedRegex(@"^Ascendancy([A-Za-z]+[0-9]+)Start_*$")]
    private static partial Regex AscendancyStart();
}
