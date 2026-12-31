using System.Net.Http.Json;
using System.Text.Json;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>The prices of one category, as fetched.</summary>
/// <param name="Prices">Every usable price, in Divine Orbs.</param>
/// <param name="Earlier">The daily prices of the past week.</param>
public record FetchedPrices(SeenPrice[] Prices, EarlierPrices[] Earlier);

/// <summary>
/// Reads poe.ninja's public economy endpoints. They promise no stability, so anything missing is skipped
/// rather than guessed, and only the economy endpoints are used, as poe.ninja asks.
/// </summary>
/// <param name="http">The client, with its base address and User-Agent set.</param>
public class PoeNinja(HttpClient http)
{
    /// <summary>Categories traded on the currency exchange.</summary>
    public static readonly string[] ExchangeCategories =
    [
        "Currency", "Fragments", "Essences", "Runes", "SoulCores", "Idols", "UncutGems", "LineageSupportGems", "Abyss",
        "Ritual", "Expedition", "Delirium", "Breach", "Verisium", "Forgemarks"
    ];

    /// <summary>Categories of unique items, priced from stash tab listings.</summary>
    public static readonly string[] UniqueCategories =
        ["UniqueWeapons", "UniqueArmours", "UniqueAccessories", "UniqueFlasks", "UniqueCharms", "UniqueJewels", "UniqueTablets", "UniqueSanctumRelics"];

    /// <summary>Reads the leagues, the current one first.</summary>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>The league names.</returns>
    public async Task<string[]> Leagues(CancellationToken cancellationToken)
    {
        var leagues = await http.GetFromJsonAsync<JsonElement>("poe2/api/economy/leagues", cancellationToken);
        return [.. leagues.EnumerateArray().Select(league => Text(league, "id")).Where(id => id.Length > 0)];
    }

    /// <summary>Reads the prices of one category.</summary>
    /// <param name="league">The league.</param>
    /// <param name="category">One of the categories above.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>The prices; empty when the league has none.</returns>
    public async Task<FetchedPrices> Prices(string league, string category, CancellationToken cancellationToken)
    {
        var unique = UniqueCategories.Contains(category);
        var path = unique ? "stash/current/item/overview" : "exchange/current/overview";
        var overview = await http.GetFromJsonAsync<JsonElement>(
            $"poe2/api/economy/{path}?league={Uri.EscapeDataString(league)}&type={category}", cancellationToken);
        return Read(overview, unique);
    }

    internal static FetchedPrices Read(JsonElement overview, bool unique)
    {
        if (DivinePerPrimary(overview) is not { } rate || !overview.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array)
            return new([], []);

        var names = unique || !overview.TryGetProperty("items", out var items)
            ? []
            : items.EnumerateArray().DistinctBy(item => Text(item, "id")).ToDictionary(item => Text(item, "id"), item => Text(item, "name"));
        var prices = new List<SeenPrice>();
        var earlier = new List<EarlierPrices>();
        foreach (var line in lines.EnumerateArray())
        {
            // Two entries of a unique can differ only in being corrupted; the plain one is what people ask about.
            if (unique && line.TryGetProperty("corrupted", out var corrupted) && corrupted.ValueKind == JsonValueKind.True)
                continue;
            var id = Text(line, unique ? "detailsId" : "id");
            var name = unique ? Text(line, "name") : names.GetValueOrDefault(id, string.Empty);
            var divine = Number(line, "primaryValue") * rate;
            if (id.Length == 0 || name.Length == 0 || divine is not > 0 || prices.Exists(price => price.ItemId == id))
                continue;

            var volume = unique ? Number(line, "listingCount") : Number(line, "volumePrimaryValue") * rate;
            prices.Add(new(id, name, unique ? Text(line, "baseType") : string.Empty, divine.Value, volume ?? 0));
            if (Week(line, unique ? "sparkLine" : "sparkline", divine.Value) is { Length: > 0 } week)
                earlier.Add(new(id, week));
        }
        return new([.. prices], [.. earlier]);
    }

    // The sparkline holds percentages against the price a week ago; the last one is today's.
    static double[] Week(JsonElement line, string property, double today)
    {
        if (!line.TryGetProperty(property, out var spark) || spark.ValueKind != JsonValueKind.Object || !spark.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array || Number(spark, "totalChange") is not { } total || total <= -100)
        {
            return [];
        }

        var start = today / (1 + (total / 100));
        return [.. data.EnumerateArray().SkipLast(1).Where(point => point.ValueKind == JsonValueKind.Number)
            .Select(point => start * (1 + (point.GetDouble() / 100))).Where(price => price > 0)];
    }

    static double? DivinePerPrimary(JsonElement overview)
    {
        if (!overview.TryGetProperty("core", out var core))
            return null;
        if (Text(core, "primary") == "divine")
            return 1;
        return core.TryGetProperty("rates", out var rates) ? Number(rates, "divine") : null;
    }

    static string Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

    static double? Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
}
