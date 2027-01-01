using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class PlayTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "followed_build", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read the guide a character follows, its stages and passive counts, and what is known about the character's tree. Defaults to the last played character. A count from the game log is an estimate.")]
    public async Task<JsonObject> FollowedBuild(string? character = null, CancellationToken cancellationToken = default)
    {
        var row = (await almanac.Rows(Query.FollowedBuild, cancellationToken, ("character", character?.Trim() ?? string.Empty))).FirstOrDefault();
        var name = row?.Text("character") ?? character;
        var link = almanac.Link(string.IsNullOrEmpty(name) ? "/follow" : $"/follow?character={Uri.EscapeDataString(name)}");
        if (row is null)
            return new() { ["link"] = link, ["following"] = false };

        var result = row.Cite(link, "character", "shownStage", "workedOutStage", "chosenStage", "class", "ascendancy", "level", "gemsAt");
        result["following"] = true;
        result["guideName"] = row["build"]?["name"]?.DeepClone();
        result["guide"] = row["build"]?["guide"].Pick("class", "ascendancy", "level", "omittedStages");
        result["stageChoiceMissing"] = row["build"]?["chosen"] is not null && row["chosenStage"] is null;
        result["tree"] = row["tree"].Pick("at", "fromLog", "treeVersion", "passives", "unknown");
        return result.With("stages", row["stages"].Objects(), stage => stage.Pick("title", "passives", "unknown"), max: 32);
    }

    [McpServerTool(Name = "permanent_rewards", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read a character's campaign reward checklist and totals. Rows distinguish taken, visited and not visited. A log match marked guessed is not a confirmed reward. Defaults to the last played character.")]
    public async Task<JsonObject> PermanentRewards(string? character = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var list = (await almanac.Rows(Query.Rewards, cancellationToken)).FirstOrDefault(row => row.Matches("id", character));
        var link = almanac.Link("/rewards");
        var page = CitedRows.Page(link, list?["rows"].Objects() ?? [], limit, row => row.Cite(link,
            "id", "act", "areaName", "how", "gives", "choices", "state", "choice", "ticked", "guessed", "sessionId"));
        page["character"] = list?["id"]?.DeepClone();
        page["totals"] = list?["totals"]?.DeepClone();
        return page;
    }

    [McpServerTool(Name = "recent_sessions", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the latest sessions with time per type of area (seconds), maps, deaths and levels. The log cannot say which league was played, and who was playing is inferred.")]
    public async Task<JsonObject> RecentSessions(int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var rows = await almanac.FirstRows(Query.Sessions, limit, cancellationToken);
        return CitedRows.Page(almanac.Link("/sessions"), rows, limit, row => row.Cite(almanac.Link($"/sessions/{Uri.EscapeDataString(row.Text("id"))}"),
            "id", "startedAt", "endedAt", "characters", "characterAssumed", "areas", "maps", "deaths", "levelsGained", "highestLevel",
            "campaignSeconds", "mapSeconds", "townSeconds", "otherSeconds"));
    }

    [McpServerTool(Name = "characters", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the characters the player has claimed, with levels, play time in seconds, maps and deaths. Which visits belong to them is partly inferred.")]
    public async Task<JsonObject> Characters(int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var rows = await almanac.FirstRows(Query.Characters, limit, cancellationToken);
        return CitedRows.Page(almanac.Link("/characters"), rows, limit, row => row.Cite(almanac.Link($"/characters/{Uri.EscapeDataString(row.Text("id"))}"),
            "id", "class", "level", "deaths", "playedSeconds", "townSeconds", "maps", "firstSeenAt", "lastSeenAt", "lastArea"));
    }

    [McpServerTool(Name = "deaths", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deaths, optionally filtered. perArea counts every death by area, the deadliest first: use it for where or how often. rows are only the latest deaths, one by one. The log does not say what killed the character.")]
    public async Task<JsonObject> Deaths(string? area = null, string? character = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/deaths");
        var areas = await almanac.Rows(Query.Deaths, cancellationToken);
        var matches = areas.Where(row => row.Matches("areaName", area))
            .SelectMany(row => row["deaths"].Objects().Where(death => death.Matches("character", character)).Select(death => (Area: row, Death: death)))
            .OrderByDescending(match => match.Death.Time("at")).ToArray();
        var page = CitedRows.Page(link, matches, limit, match =>
        {
            var row = match.Death.Cite(link, "at", "character", "characterLevel", "areaLevel", "secondsIn");
            row["areaName"] = match.Area.Text("areaName");
            row["areaCode"] = match.Area.Text("id");
            return row;
        });
        page["deaths"] = matches.Length;
        return page.With("perArea", matches.GroupBy(match => match.Area).OrderByDescending(group => group.Count()).Select(group => new JsonObject
        {
            ["areaName"] = group.Key.Text("areaName"),
            ["deaths"] = group.Count(),
            ["visits"] = group.Key.Number("visits"),
            ["secondsPlayed"] = group.Key.Number("secondsPlayed")
        }), row => row);
    }

    [McpServerTool(Name = "map_runs", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List map runs, latest or shortest first, with time inside in seconds and yield in Divine Orbs. Time inside is not a confirmed clear.")]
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
