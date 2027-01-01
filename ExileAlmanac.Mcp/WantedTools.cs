using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class WantedTools(AlmanacQueries almanac)
{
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
