using System.Collections.Frozen;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>An item that can be traded on the currency exchange.</summary>
/// <param name="Id">The last part of the game's own identifier.</param>
/// <param name="Name">Its name.</param>
/// <param name="Category">The category it is shown in.</param>
public record Good(string Id, string Name, string Category);

/// <summary>Names the items of the currency exchange, which publishes only the game's own identifiers.</summary>
public static partial class Goods
{
    /// <summary>The Divine Orb.</summary>
    public const string Divine = "CurrencyModValues";

    /// <summary>The Exalted Orb.</summary>
    public const string Exalted = "CurrencyAddModToRare";

    /// <summary>The Chaos Orb.</summary>
    public const string Chaos = "CurrencyRerollRare";

    /// <summary>The category of items newer than this almanac.</summary>
    public const string NewItems = "New";

    static readonly FrozenDictionary<string, Good> _known = Load();

    /// <summary>Shortens the game's identifier to its last part, which is unique among traded items.</summary>
    /// <param name="path">The identifier, such as Metadata/Items/Currency/CurrencyModValues.</param>
    /// <returns>The last part.</returns>
    public static string IdOf(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>Finds an item. One that a patch added after this almanac was made gets a readable form of its identifier as name.</summary>
    /// <param name="id">The shortened identifier.</param>
    /// <returns>The item.</returns>
    public static Good Find(string id) => _known.GetValueOrDefault(id) ?? new(id, WordStart().Replace(id, " "), NewItems);

    static FrozenDictionary<string, Good> Load()
    {
        using var stream = typeof(Goods).Assembly.GetManifestResourceStream("ExileAlmanac.Market.Prices.Collecting.goods.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string[]>>(stream)!.ToFrozenDictionary(good => good.Key, good => new Good(good.Key, good.Value[0], good.Value[1]));
    }

    [GeneratedRegex("(?<=[a-z])(?=[A-Z0-9])")]
    private static partial Regex WordStart();
}
