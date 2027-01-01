using System.ComponentModel;
using System.Text.Json.Nodes;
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
