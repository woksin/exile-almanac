using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class FarmTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "drops_and_rates", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Recorded drops per 100 maps, overall, by strategy and by area, with the number of maps counted and values in Divine Orbs. Only drops the player recorded count.")]
    public async Task<JsonObject> DropsAndRates(
        [Description("Part of a strategy or area name.")] string? name = null,
        int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/drops");
        var rates = await almanac.Rows(Query.DropRates, cancellationToken);
        return CitedRows.Page(link, rates.Where(row => row.Matches("name", name)), limit, row => Rate(row, link));
    }

    [McpServerTool(Name = "waystone_modifiers", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deaths, times and noted yields in the player's maps with a waystone modifier against their maps without it. Only maps whose waystone the player recorded count. Modifiers come several at a time, so a difference is not proof of a cause; difference is about maps with a death, and timePercent is against the usual time in the same map without the modifier, where 100 is the same.")]
    public async Task<JsonObject> WaystoneModifiers(
        [Description("Part of a modifier, with # for a number.")] string? modifier = null,
        int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/waystones");
        var tolls = await almanac.Rows(Query.ModifierTolls, cancellationToken);
        return CitedRows.Page(link, tolls.Where(row => row.Matches("pattern", modifier)), limit, row => row.Cite(
            link, "pattern", "runsWith", "deathsWith", "runsWithout", "deathsWithout", "runsNeeded", "enough", "difference", "timedRuns", "timedRunsNeeded", "timePercent",
            "yieldsWith", "yieldWith", "yieldsWithout", "yieldWithout").Say("difference", Words.RateDifference));
    }

    [McpServerTool(Name = "crafts", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List crafts in a league: the plan made beforehand, what was spent and the result, all in Divine Orbs as recorded by the player.")]
    public async Task<JsonObject> Crafts(string? league = null, int limit = 10, CancellationToken cancellationToken = default)
    {
        var selected = await almanac.SelectedLeague(league, cancellationToken);
        var crafts = await almanac.Rows(Query.Crafts, cancellationToken, ("league", selected));
        var plans = await almanac.Rows(Query.CraftPlans, cancellationToken, ("league", selected));
        var link = almanac.Link("/crafts");

        // A craft started from a plan keeps the plan's ID, so a plan without a craft has not been started.
        var waiting = plans.Where(plan => crafts.All(craft => craft.Text("id") != plan.Text("id")))
            .Select(plan => (Craft: (JsonObject?)null, Plan: (JsonObject?)plan));
        var all = waiting.Concat(crafts.Select(craft => (Craft: (JsonObject?)craft, Plan: plans.FirstOrDefault(plan => plan.Text("id") == craft.Text("id")))));
        var page = CitedRows.Page(link, all, limit, match => Craft(match.Craft, match.Plan, link));
        page["league"] = selected;
        return page;
    }

    [McpServerTool(Name = "exchange", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("The currency exchange over the last day, in Divine Orbs: busiest items and conversion loops that ended above one, or one item's trade and payments. Past averages, not offers.")]
    public async Task<JsonObject> Exchange(
        [Description("An item ID from item_prices or from this tool. Omit for the overview.")] string? itemId = null,
        int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            var link = almanac.Link("/exchange");
            var busy = await almanac.Rows(Query.BusyItems, cancellationToken);
            var page = CitedRows.Page(link, busy, limit, item => item.Cite(ItemLink(item.Text("id")), "id", "name", "divineEach", "divinePerHour", "hoursOnOffer"));
            var loops = await almanac.Rows(Query.Loops, cancellationToken);
            return page.With("loops", loops, loop => loop.Cite(link, "startName", "thinnestDivine", "hoursAbove", "hoursSeen")
                .With("steps", loop["steps"].Objects(), step => step.Pick("name", "amount")), 10);
        }

        var itemLink = ItemLink(itemId.Trim());
        var trade = (await almanac.Rows(Query.ItemTrade, cancellationToken, ("itemId", itemId.Trim()))).FirstOrDefault();
        var hours = (trade?["day"]).Objects().OrderByDescending(hour => hour.Time("endedAt"));
        var result = CitedRows.Page(itemLink, hours, limit, hour => hour.Cite(itemLink, "endedAt", "divine"));
        if (trade is null)
            return result;
        var summary = trade.Cite(itemLink, "id", "name", "divineEach", "countPerHour", "divinePerHour", "onOffer", "hoursOnOffer")
            .With("payments", trade["payments"].Objects(), Payment);
        summary["dearest"] = trade["dearest"] is JsonObject dearest ? Payment(dearest) : null;
        summary["cheapest"] = trade["cheapest"] is JsonObject cheapest ? Payment(cheapest) : null;
        result["summary"] = summary;
        return result;
    }

    string ItemLink(string itemId) => almanac.Link($"/exchange/{Uri.EscapeDataString(itemId)}");

    static JsonNode? Payment(JsonObject payment) => payment.Pick("name", "rate", "lowestRate", "highestRate", "divineEach", "divinePerHour", "share");

    static JsonObject Rate(JsonObject rate, string link)
    {
        var enough = rate["enough"]?.GetValue<bool>() == true;
        var row = rate.Cite(link, "scope", "name", "maps", "mapsNeeded", "enough").Say("scope", Words.DropScope);
        if (!enough)
            row["note"] = $"Too few maps for a rate: {rate.Number("maps")} counted, {rate.Number("mapsNeeded")} needed.";
        else
            foreach (var worth in new[] { "thenDivine", "nowDivine", "unpriced" })
                row[worth] = rate[worth]?.DeepClone();
        string[] fields = enough ? ["name", "found", "mapsWith", "per100", "low", "high"] : ["name", "found", "mapsWith"];
        return row.With("items", rate["items"].Objects(), item => item.Pick(fields), 10);
    }

    static JsonObject Craft(JsonObject? craft, JsonObject? plan, string link)
    {
        JsonObject row;
        if (craft is null)
        {
            row = plan!.Cite(link, "id", "goal");
            row["state"] = "Planned, not started";
        }
        else
        {
            row = craft.Cite(link, "id", "goal", "state", "baseDivine", "spentDivine", "resultDivine", "lesson", "startedAt", "finishedAt")
                .Say("state", Words.CraftState)
                .With("steps", craft["steps"].Objects(), step => step.Pick("at", "name", "count", "divineEach", "note"));
            row["base"] = craft["base"].Pick("name", "base");
        }

        if (plan is not null)
        {
            row["plan"] = plan.Pick("plannedAt", "baseDivine", "stopDivine")!
                .With("steps", plan["steps"].Objects(), step => step.Pick("name", "perTry", "percent", "tries", "divineEach"));
        }

        return row;
    }
}
