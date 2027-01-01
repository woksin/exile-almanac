using System.ComponentModel;
using System.Globalization;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

sealed class HistoryTools(AlmanacQueries almanac)
{
    [McpServerTool(Name = "builds", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List a character's saved build versions, newest first, with what changed from the version before and the play before and after it (seconds).")]
    public async Task<JsonObject> Builds(
        [Description("Character name from the characters tool.")] string character,
        int limit = 5, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(character))
            throw new McpException("Name a character from the characters tool.");
        var link = almanac.Link("/builds");
        var steps = await almanac.Rows(Query.BuildSteps, cancellationToken, ("character", character.Trim()));
        return CitedRows.Page(link, steps.OrderByDescending(step => step.Time("usedFrom")), limit, step => Version(step, link));
    }

    [McpServerTool(Name = "patch_changes", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("For a character's latest saved build, show which passives changed in exports published after it was saved, including old and new stats and gained or lost connections. Published dates are export dates, not patch release dates.")]
    public async Task<JsonObject> PatchChanges(
        [Description("Character name from the characters tool.")] string character,
        int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(character))
            throw new McpException("Name a character from the characters tool.");
        var name = character.Trim();
        var link = almanac.Link($"/builds?character={Uri.EscapeDataString(name)}");
        var report = (await almanac.Rows(Query.PatchChanges, cancellationToken,
            ("character", name), ("version", Guid.Empty.ToString()))).FirstOrDefault();
        var patches = (report?["after"]).Objects();
        var changes = patches.SelectMany(patch => (patch["changes"]).Objects().Select(change => (Patch: patch, Change: change)));
        var page = CitedRows.Page(link, changes, limit, match =>
        {
            var row = match.Change.Cite(link, "number", "nameBefore", "nameAfter", "kindBefore", "kindAfter", "statsBefore", "statsAfter",
                "isNew", "isGone", "connectionsAdded", "connectionsRemoved");
            row["patch"] = match.Patch.Text("name");
            row["commit"] = match.Patch.Text("commit");
            row["published"] = match.Patch.Text("published");
            return row;
        });
        page["hasSavedVersion"] = report is not null;
        return page.With("patchesAfterSave", patches, patch =>
        {
            var summary = patch.Cite(link, "name", "commit", "published");
            summary["changedPassives"] = (patch["changes"]).Objects().Length;
            return summary;
        });
    }

    [McpServerTool(Name = "passive_order", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the passives a character has by the clicks in the game log, in the order picked, latest first, with the level. The log does not say whether a click was confirmed; doubtfulClicks counts those that do not fit.")]
    public async Task<JsonObject> PassiveOrder(
        [Description("Character name from the characters tool.")] string character,
        int limit = 20, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(character))
            throw new McpException("Name a character from the characters tool.");
        var tree = (await almanac.Rows(Query.TreeByLog, cancellationToken, ("character", character.Trim()))).FirstOrDefault();
        var page = CitedRows.Page(almanac.Link("/builds"), (tree?["order"]).Objects().Reverse(), limit, click => click.Cite(almanac.Link($"/sessions/{click.Text("sessionId")}"), "name", "level", "at"));
        page["clicks"] = tree?.Number("clicks") ?? 0;
        page["doubtfulClicks"] = (tree?["doubts"]).Objects().Length;
        return page;
    }

    [McpServerTool(Name = "gear_history", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List what each character wore in which period, newest first, with levels, seconds played and deaths. It knows only recorded items. Weapon damage per second is from copied properties, without skill, passive or support gem effects.")]
    public async Task<JsonObject> GearHistory(string? character = null, int limit = 10, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/gear");
        var characters = await almanac.Rows(Query.Gear, cancellationToken);
        var periods = characters.Where(row => row.Matches("id", character))
            .SelectMany(row => row["history"].Objects().Select(period => (Character: row.Text("id"), Period: period)))
            .OrderByDescending(match => match.Period.Time("from"));
        return CitedRows.Page(link, periods, limit, match => Worn(match.Character, match.Period, link));
    }

    [McpServerTool(Name = "session_plans", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List session plans against what was done. Time planned is in minutes, time played and estimates in seconds; estimates come from the player's own history.")]
    public async Task<JsonObject> SessionPlans(int limit = 10, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/plan");
        var plans = await almanac.Rows(Query.Plans, cancellationToken);
        return CitedRows.Page(link, plans.OrderByDescending(plan => plan.Time("plannedAt")), limit, plan => Plan(plan, link));
    }

    [McpServerTool(Name = "personal_bests", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Fastest times in seconds per map and per campaign act, from the player's own runs only. Area levels and characters differ, so compare with care.")]
    public async Task<JsonObject> PersonalBests(string? map = null, int limit = CitedRows.DefaultLimit, CancellationToken cancellationToken = default)
    {
        var link = almanac.Link("/maps");
        var maps = await almanac.Rows(Query.MapPace, cancellationToken);
        var page = CitedRows.Page(link, maps.Where(row => row.Matches("areaName", map)), limit, row => row.Cite(link,
            "areaName", "runs", "counted", "fastestSeconds", "fastestLevel", "fastestAt", "medianSeconds", "latestSeconds", "trendSeconds"));
        var campaign = almanac.Link("/campaign");
        var splits = await almanac.Rows(Query.Splits, cancellationToken);
        page["acts"] = new JsonArray([.. splits
            .SelectMany(row => row["acts"].Objects().Select(act => (Character: row.Text("id"), Act: act)))
            .Where(match => match.Act["complete"]?.GetValue<bool>() == true)
            .GroupBy(match => match.Act.Number("act"))
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var fastest = group.MinBy(match => match.Act.Number("seconds"));
                return new JsonObject
                {
                    ["link"] = campaign,
                    ["act"] = group.Key,
                    ["fastestSeconds"] = fastest.Act.Number("seconds"),
                    ["character"] = fastest.Character,
                    ["charactersCounted"] = group.Count()
                };
            })]);
        return page;
    }

    [McpServerTool(Name = "since", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("A short briefing of what happened since a date: a few lines picked by the almanac, not everything. Times are in seconds and money in Divine Orbs.")]
    public async Task<JsonObject> Since(
        [Description("ISO date (2025-06-30) or time (2025-06-30T18:00), local unless it has an offset.")] string date,
        string? league = null, CancellationToken cancellationToken = default)
    {
        var moment = SinceDate.Parse(date, TimeZoneInfo.Local);
        var selected = await almanac.SelectedLeague(league, cancellationToken);
        var lines = await almanac.Rows(Query.SinceLastHere, cancellationToken,
            ("since", moment.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)), ("league", selected));
        var link = almanac.Link("/");
        var page = CitedRows.Page(link, lines, CitedRows.DefaultLimit, line => line.Cite(link,
            "kind", "name", "count", "seconds", "maps", "levels", "deaths", "divine", "before", "after").Say("kind", Words.BriefingKind));
        page["since"] = moment.ToString("O", CultureInfo.InvariantCulture);
        page["league"] = selected;
        return page;
    }

    [McpServerTool(Name = "league_story", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("The highlights on the almanac's league page: play time in seconds, maps, deaths, best days and biggest finds in Divine Orbs.")]
    public async Task<JsonObject> LeagueStory(
        [Description("ISO date the league started for the player. Omit to count everything logged.")] string? since = null,
        string? league = null, CancellationToken cancellationToken = default)
    {
        var from = string.IsNullOrWhiteSpace(since) ? 0 : Math.Max(0, SinceDate.Parse(since, TimeZoneInfo.Local).ToUnixTimeSeconds());
        var selected = await almanac.SelectedLeague(league, cancellationToken);
        var rows = await almanac.Rows(Query.Story, cancellationToken, ("league", selected), ("since", from.ToString(CultureInfo.InvariantCulture)));
        var link = almanac.Link("/league");
        var page = CitedRows.Page(link, rows, 1, story => Highlights(story, link));
        page["league"] = selected;
        return page;
    }

    [McpServerTool(Name = "then_and_now", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Two of the player's own starts (leagues they marked, or characters) at the same hours played or days in: level, maps, deaths, campaign finished (1 is yes) and vault worth in Divine Orbs.")]
    public async Task<JsonObject> ThenAndNow(
        [Description("A start id from choices. Omit for the latest.")] string? first = null,
        [Description("A start id from choices. Omit for the one before.")] string? second = null,
        [Description("hours (played, the default) or days (since the start).")] string clock = "hours",
        [Description("ISO date the player says their current league started, if they gave one.")] string? since = null,
        CancellationToken cancellationToken = default)
    {
        var from = string.IsNullOrWhiteSpace(since) ? 0 : Math.Max(0, SinceDate.Parse(since, TimeZoneInfo.Local).ToUnixTimeSeconds());
        var link = almanac.Link("/then-and-now");
        var rows = await almanac.Rows(
            Query.TwoStarts, cancellationToken,
            ("first", string.IsNullOrWhiteSpace(first) ? "default" : first), ("second", string.IsNullOrWhiteSpace(second) ? "default" : second),
            ("clock", clock == "days" ? "days" : "hours"), ("leagueStart", from.ToString(CultureInfo.InvariantCulture)));
        return CitedRows.Page(link, rows, 1, result => SideBySide(result, link));
    }

    static JsonObject SideBySide(JsonObject result, string link)
    {
        var cited = result.Cite(link, "now");
        cited["clock"] = result.Text("id");
        cited.With("choices", result["choices"].Objects(), choice => choice.Pick("id", "kind", "name", "startedAt")!.Say("kind", Words.StartKind));
        cited.With("sides", result["sides"].Objects(), side =>
        {
            var picked = side.Pick("length", "playedSeconds")!;
            picked["start"] = side["start"].Pick("id", "kind", "name", "startedAt")!.Say("kind", Words.StartKind);
            picked.With("atNow", side["lines"].Objects(), line => line.Pick("measure", "atNow")!.Say("measure", Words.StartMeasure));
            return picked;
        });
        return cited;
    }

    static JsonObject Version(JsonObject step, string link)
    {
        var version = step.Cite(link, "id", "note", "usedFrom", "usedUntil", "level", "class", "ascendancy", "mainSkill");
        foreach (var period in new[] { "before", "after" })
            version[period] = step[period].Pick("levelAtStart", "levelAtEnd", "playedSeconds", "assumedSeconds", "maps", "deaths");
        if (step["changes"] is not JsonObject changes)
            return version;
        var changed = changes.Pick("levelBefore", "classBefore", "ascendancyBefore", "mainSkillBefore", "mostlyDifferent", "otherTree", "notesChanged")!;
        foreach (var passives in new[] { "passivesAdded", "passivesRemoved", "passivesMoved" })
            changed[passives] = (changes[passives] as JsonArray)?.Count ?? 0;
        changed.With("skills", changes["skills"].Objects(), skill => skill.Pick("skill", "kind", "enabledBefore", "enabledAfter")!
            .Say("kind", Words.ChangeKind)
            .With("added", skill["added"].Objects(), gem => gem.Pick("name", "level", "quality"))
            .With("removed", skill["removed"].Objects(), gem => gem.Pick("name", "level", "quality"))
            .With("changed", skill["changed"].Objects(), gem => new JsonObject
            {
                ["before"] = gem["before"].Pick("name", "level", "quality", "enabled"),
                ["after"] = gem["after"].Pick("name", "level", "quality", "enabled")
            }));
        changed.With("items", changes["items"].Objects(), item =>
        {
            var row = item.Pick("slot", "sameItem")!;
            row["before"] = item["before"].Pick("name", "base");
            row["after"] = item["after"].Pick("name", "base");
            return row.With("highlights", item["highlights"].Objects(), stat => stat.DeepClone(), 8);
        });
        changed.With("stats", changes["stats"].Objects(), stat => stat.DeepClone(), 30);
        version["changes"] = changed;
        return version;
    }

    static JsonObject Worn(string character, JsonObject period, string link)
    {
        var row = period.Cite(link, "from", "to", "level", "levelAfter", "playedSeconds");
        row["character"] = character;
        return row
            .With("changes", period["changes"].Objects(), change => change.Pick("slot", "item", "before")!.Say("slot", Words.GearSlot))
            .With("worn", period["worn"].Objects(), worn =>
            {
                var slot = worn.Pick("slot")!.Say("slot", Words.GearSlot);
                slot["item"] = worn["item"].Pick("name", "base");
                if (worn["numbers"] is JsonObject numbers)
                    slot["numbers"] = numbers.DeepClone();
                return slot;
            })
            .With("resistances", period["resistances"].Objects(), resistance => resistance.Pick("element", "total", "maximum", "missing")!.Say("element", Words.GearStat))
            .With("deaths", period["deaths"].Objects(), death => death.Pick("areaName", "act", "kind", "count")!.Say("kind", Words.AreaKind));
    }

    static JsonObject Plan(JsonObject plan, string link)
    {
        var row = plan.Cite(link, "id", "plannedAt", "current", "minutes", "secondsPlayed", "deaths", "levels")
            .With("steps", plan["steps"].Objects(), step => step.Pick("kind", "target", "name", "done", "doneAt", "tickedByPlayer")!.Say("kind", Words.PlanStepKind));
        if (plan["outlook"] is JsonObject outlook)
        {
            row["estimate"] = outlook.Pick("fit", "seconds")!.Say("fit", Words.PlanFit)
                .With("steps", outlook["steps"].Objects(), step => step.Pick("basis", "seconds")!.Say("basis", Words.EstimateBasis));
        }

        return row;
    }

    static JsonObject Highlights(JsonObject story, string link)
    {
        var row = story.Cite(link, "from", "to", "seconds", "townSeconds", "sessions", "maps", "usualMapSeconds", "areas", "deaths");
        foreach (var day in new[] { "bestDay", "worstDay" })
            row[day] = story[day].Pick("day", "seconds", "maps", "levels", "deaths");
        row["first"] = story["first"].Pick("name", "at");
        row["last"] = story["last"].Pick("name", "at");
        row["favourite"] = story["favourite"].Pick("name", "kind", "seconds", "stays")?.Say("kind", Words.AreaKind);
        row["deadliest"] = story["deadliest"].Pick("name", "deaths", "stays", "secondsIn", "returnedAfter");
        row["longest"] = story["longest"].Pick("startedAt", "endedAt", "areas", "deaths", "usualSeconds");
        row["richest"] = story["richest"].Pick("at", "divine", "topItem", "topDivine", "counts");
        row["sale"] = story["sale"].Pick("item", "divine", "askedDivine", "seconds", "sold", "allDivine");
        row["craft"] = story["craft"].Pick("goal", "spentDivine", "resultDivine", "finished", "topItem", "topDivine", "crafts");
        return row.With("characters", story["climbs"].Objects(), climb => climb.Pick("name", "class", "level", "slowestLevel", "slowestSeconds"));
    }
}
