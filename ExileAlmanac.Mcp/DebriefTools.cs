using System.ComponentModel;
using System.Globalization;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class DebriefTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "session_debrief", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Get a session's ordered visits, differences from the player's own history and estimated price moves for counted items. Character attribution can be uncertain. The league parameter only selects the price source.")]
    public async Task<JsonObject> SessionDebrief(
        [Description("Session ID from recent_sessions, or from a Sessions link.")] string sessionId,
        string? league = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(sessionId, out var id))
            throw new McpException("Use a session ID from recent_sessions or from the session's almanac link.");
        var link = almanac.Link($"/sessions/{id}");
        var selected = await almanac.League(league, cancellationToken);
        var rows = await almanac.Rows(Query.SessionDebrief, cancellationToken, ("sessionId", id.ToString()), ("league", selected));
        return Summarize(rows.FirstOrDefault(), link, limit, _ => link);
    }

    [McpServerTool(Name = "week_debrief", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Get a week's sessions in play order, differences from the player's own history and counted-item price moves. Defaults to the latest week with play. Weeks start Monday locally; the log does not identify the played league.")]
    public async Task<JsonObject> WeekDebrief(
        [Description("The week's Monday (YYYY-MM-DD). Omit for the latest recorded week.")] string? weekId = null,
        string? league = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(weekId))
        {
            var weeks = await almanac.FirstRows(Query.Weeks, 1, cancellationToken);
            if (weeks.Length == 0)
                return Empty(almanac.Link("/weeks"), limit);
            weekId = weeks[0].Text("id");
        }
        if (!DateOnly.TryParseExact(weekId, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) || day.DayOfWeek != DayOfWeek.Monday)
            throw new McpException("Use the date of the week's Monday as YYYY-MM-DD.");

        var link = almanac.Link($"/weeks#week-{weekId}");
        var selected = await almanac.League(league, cancellationToken);
        var rows = await almanac.Rows(Query.WeekDebrief, cancellationToken, ("weekId", weekId), ("league", selected));
        return Summarize(rows.FirstOrDefault(), link, limit, entry =>
            almanac.Link($"/sessions/{Uri.EscapeDataString(entry.Text("sessionId"))}"));
    }

    JsonObject Summarize(JsonObject? note, string link, int limit, Func<JsonObject, string> entryLink)
    {
        if (note is null)
            return Empty(link, limit);
        var page = CitedRows.Page(link, note["entries"].Objects(), limit, entry => entry.Cite(entryLink(entry),
            "sessionId", "at", "name", "seconds", "deaths", "levels", "rewards"));
        var summary = note.Cite(link, "id", "date", "characters", "characterUncertain", "seconds", "maps", "deaths", "hasPriorPeriods", "isPartial");
        summary["priceLeague"] = note.Text("league");
        summary["comparisons"] = new JsonArray([.. note["comparisons"].Objects().Select(change => change.Cite(link,
            "measure", "name", "level", "recorded", "typical", "sample", "newBest").Say("measure", Words.ComparedMeasure))]);
        summary["priceMoves"] = new JsonArray([.. note["priceMoves"].Objects().Select(move => move.Cite(
            almanac.Link($"/prices/{Uri.EscapeDataString(move.Text("itemId"))}"), "itemId", "name", "at", "before", "after"))]);
        page["summary"] = summary;
        return page;
    }

    static JsonObject Empty(string link, int limit) => CitedRows.Page<JsonObject>(link, [], limit, row => row);
}
