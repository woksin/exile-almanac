using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExileAlmanac.Journal.Areas;

/// <summary>What kind of place an area is, which decides which screens count it.</summary>
public enum AreaKind
{
    Unknown = 0,
    Campaign = 1,
    Town = 2,
    Hideout = 3,
    Map = 4,
    Trial = 5,
    Endgame = 6
}

/// <summary>A place in the game, identified by the code the game writes to its log.</summary>
/// <param name="Code">The area code, such as <c>G1_4</c>.</param>
/// <param name="Name">The English name.</param>
/// <param name="Act">The campaign act, or 0 outside the campaign.</param>
/// <param name="Level">The area's base monster level.</param>
/// <param name="Kind">The kind of place.</param>
public record Area(string Code, string Name, int Act, int Level, AreaKind Kind);

/// <summary>The areas known to this version of the almanac.</summary>
public static class AreaCatalog
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    static readonly FrozenDictionary<string, Area> _areas = Load();

    /// <summary>Gets every known area.</summary>
    public static IReadOnlyCollection<Area> All => _areas.Values;

    /// <summary>
    /// Finds an area by its code. A code from a newer game version gives an area named after the code,
    /// so a patch never hides what was played.
    /// </summary>
    /// <param name="code">The code from the log.</param>
    /// <returns>The known area, or a stand-in.</returns>
    public static Area Find(string code) =>
        _areas.TryGetValue(code, out var area) ? area : new(code, Readable(code), 0, 0, Guess(code));

    static AreaKind Guess(string code) =>
        code.Contains("Hideout", StringComparison.Ordinal) ? AreaKind.Hideout :
        code.EndsWith("_town", StringComparison.OrdinalIgnoreCase) ? AreaKind.Town :
        code.StartsWith("Map", StringComparison.Ordinal) ? AreaKind.Map : AreaKind.Unknown;

    static string Readable(string code) =>
        System.Text.RegularExpressions.Regex.Replace(code.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ");

    static FrozenDictionary<string, Area> Load()
    {
        using var stream = typeof(AreaCatalog).Assembly.GetManifestResourceStream("ExileAlmanac.Journal.Areas.areas.json")!;
        return JsonSerializer.Deserialize<Area[]>(stream, _json)!.ToFrozenDictionary(area => area.Code);
    }
}
