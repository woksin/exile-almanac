using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class PlayTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "recent_sessions", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the latest recorded sessions, with time by type of area, maps, deaths and levels. The log can only infer who was playing and does not identify a league.")]
    public async Task<JsonObject> RecentSessions(int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var rows = await almanac.FirstRows(Query.Sessions, limit, cancellationToken);
        return CitedRows.Page(almanac.Link("/sessions"), rows, limit, row => row.Cite(almanac.Link($"/sessions/{Uri.EscapeDataString(row.Text("id"))}"),
            "id", "startedAt", "endedAt", "characters", "characterAssumed", "areas", "maps", "deaths", "levelsGained", "highestLevel",
            "campaignSeconds", "mapSeconds", "townSeconds", "otherSeconds"));
    }

    [McpServerTool(Name = "characters", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List player-claimed characters with levels, logged play time, maps, and deaths. Characters not claimed by the player are not listed; some visits may have been attributed by inference.")]
    public async Task<JsonObject> Characters(int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var rows = await almanac.FirstRows(Query.Characters, limit, cancellationToken);
        return CitedRows.Page(almanac.Link("/characters"), rows, limit, row => row.Cite(almanac.Link($"/characters/{Uri.EscapeDataString(row.Text("id"))}"),
            "id", "class", "level", "deaths", "playedSeconds", "townSeconds", "maps", "firstSeenAt", "lastSeenAt", "lastArea"));
    }

    [McpServerTool(Name = "deaths", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List recent recorded deaths with area and character, optionally filtered by area or character. The log does not tell what killed the character.")]
    public async Task<JsonObject> Deaths(string? area = null, string? character = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/deaths");
        var areas = await almanac.Rows(Query.Deaths, cancellationToken);
        var matches = areas.Where(row => row.Matches("areaName", area))
            .SelectMany(row => row["deaths"].Objects().Where(death => death.Matches("character", character)).Select(death => (Area: row, Death: death)))
            .OrderByDescending(match => match.Death.Time("at"));
        return CitedRows.Page(link, matches, limit, match =>
        {
            var row = match.Death.Cite(link, "at", "character", "characterLevel", "areaLevel", "secondsIn");
            row["areaName"] = match.Area.Text("areaName");
            row["areaCode"] = match.Area.Text("id");
            return row;
        });
    }

    [McpServerTool(Name = "map_runs", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List recent map runs or sort shortest logged time inside first. For personal bests, compare the same map, area level and character. Time inside is not a confirmed clear and character attribution can be inferred.")]
    public async Task<JsonObject> MapRuns(
        string? map = null, string? character = null, int? areaLevel = null, bool shortestFirst = false,
        int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/maps");
        var rows = await almanac.Rows(Query.Maps, cancellationToken);
        var matches = rows.Where(row => row.Matches("areaName", map) && row.Matches("character", character) &&
            (areaLevel is null || row.Number("areaLevel") == areaLevel));
        if (shortestFirst)
            matches = matches.Where(row => row.Number("seconds") > 0).OrderBy(row => row.Number("seconds"));

        return CitedRows.Page(link, matches, limit, row => row.Cite(link, "id", "areaName", "areaCode", "areaLevel", "character",
            "startedAt", "endedAt", "seconds", "entries", "deaths", "levels", "strategy", "hasYield", "yieldDivine"));
    }
}
