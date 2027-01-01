using System.ComponentModel;
using System.Globalization;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class WantedTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "item_modifiers", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read modifier tiers, possible explanations, open slots and the ordinary roll pool for one copied equipment item. Plain Ctrl+C can be ambiguous; Ctrl+Alt+C gives the game's tiers. The catalog does not give odds and excludes jewels and waystones.")]
    public async Task<JsonObject> ItemModifiers([Description("The item's full clipboard text.")] string text, CancellationToken cancellationToken = default)
    {
        var answer = await almanac.ItemModifiers(text, cancellationToken);
        answer["link"] = almanac.Link("/modifiers");
        return answer;
    }

    [McpServerTool(Name = "gear_mix", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Find combinations of kept gear for one character. Fire, cold and lightning default to the current maximum. Other minimums are optional. Life, energy shield and movement speed are gear only. Weapon slots stay unchanged. SearchLimited means better mixes may not have been checked.")]
    public async Task<JsonObject> GearMix(
        [Description("The character name from the characters tool.")] string character,
        double? fire = null, double? cold = null, double? lightning = null, double? chaos = null,
        double? life = null, double? energyShield = null, double? movementSpeed = null,
        [Description("Slot names to leave unchanged, separated by |, for example Boots|LeftRing.")] string? locked = null,
        [Description("Notebook item IDs to exclude from the spare pieces, separated by |.")] string? excluded = null,
        [Description("Character level override. Without a known level, pieces with a readable level requirement are left out.")] int? level = null,
        bool includeOtherCharacters = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(character))
            throw new McpException("Name a character from the characters tool.");
        character = character.Trim();
        var mix = await almanac.One(Query.GearMix, cancellationToken, ("character", character),
            ("fire", Number(fire)), ("cold", Number(cold)), ("lightning", Number(lightning)), ("chaos", Number(chaos)),
            ("life", Number(life)), ("energyShield", Number(energyShield)), ("movementSpeed", Number(movementSpeed)),
            ("locked", locked ?? string.Empty), ("excluded", excluded ?? string.Empty), ("level", Number(level)),
            ("includeOtherCharacters", includeOtherCharacters ? "true" : string.Empty));
        var result = mix.Pick("character", "level", "hasWornGear", "gearOnlyResistances", "searchLimited", "now", "options", "smallestHelp") ?? new();
        result["link"] = almanac.Link($"/gear/mix?character={Uri.EscapeDataString(character)}");
        return result;
    }

    static string Number(double? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    [McpServerTool(Name = "wanted_items", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List what gear the player is looking for, including must-haves, nice-to-haves, minimum weapon damage per second and maximum prices in Divine Orbs. Optionally include closed wishes, with what they found and paid. This is the player's list, not trade data or an item valuation.")]
    public async Task<JsonObject> WantedItems(bool includeClosed = false, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/wanted");
        var wishes = await almanac.FirstRows(Query.Wishes, limit, cancellationToken, ("openOnly", includeClosed ? "false" : "true"));
        return CitedRows.Page(link, wishes, limit, wish =>
        {
            var row = wish.Cite($"{link}?wish={Uri.EscapeDataString(wish.Text("id"))}", "id", "wantedAt", "closedAt", "foundItem", "paidDivine", "daysSearched");
            var details = wish["details"].Pick("name", "itemClass", "character", "budgetDivine", "reason");
            if (details is not null && wish["details"]?["damage"].Pick("kind", "minimum") is { } damage)
                details["damage"] = damage.Say("kind", ["total", "physical", "elemental"]);
            row["details"] = details?.With("modifiers", wish["details"]?["modifiers"].Objects() ?? [], modifier => modifier.Pick("words", "minimum", "required"));
            return row;
        });
    }
}
