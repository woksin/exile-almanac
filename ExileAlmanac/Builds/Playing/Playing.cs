using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Builds.Playing;

/// <summary>A Build Planner download and what could not be carried over from the saved builds.</summary>
[ReadModel]
public record BuildFile(string FileName, string Json, BuildFileNotes Notes)
{
    /// <summary>Prepares a saved version for the game's Build Planner.</summary>
    public static ISubject<IEnumerable<BuildFile>> PlannerVersionFile(Guid version, IReadModels models) => models.Observe<BuildVersion>()
        .Select(versions => (IEnumerable<BuildFile>)[.. versions.Where(saved => saved.Id.Value == version).Select(saved => PlannerFile.Write([saved], [], whole: false))]).AsLiveQuery();

    /// <summary>Prepares the character's saved versions with levels taken from the game log.</summary>
    public static ISubject<IEnumerable<BuildFile>> PlannerHistoryFile(string character, IReadModels models) => models.Observe<BuildVersion>()
        .CombineLatest(Timeline.Observe(models), (versions, visits) => PlannerFile.ForCharacter(character, versions, visits)).AsLiveQuery();
}

static partial class PlannerFile
{
    // The file is independent of Arc's wire serializer. See Version 1 (Experimental):
    // https://www.pathofexile.com/developer/docs/game
    static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };

    internal static IEnumerable<BuildFile> ForCharacter(string character, IEnumerable<BuildVersion> versions, Visit[] visits)
    {
        BuildVersion[] own = [.. versions.Where(version => version.Character == character).OrderBy(version => version.UsedFrom)
            .ThenBy(version => version.SavedAt).ThenBy(version => version.Id.Value)];
        return own.Length == 0 ? [] : [Write(own, visits, whole: true)];
    }

    internal static BuildFile Write(BuildVersion[] versions, Visit[] visits, bool whole)
    {
        var latest = versions[^1];
        var ascendancy = PlannerCatalog.Ascendancy(latest.Build.Ascendancy);
        var notes = new PlannerNotes { UnknownAscendancy = ascendancy is null && latest.Build.Ascendancy.Length > 0 };
        var history = new PlannerHistory(PlannerHistory.Levels(versions, visits), notes);
        var saved = versions.Select(version => PlannerParts.Read(version, ascendancy, notes)).ToArray();
        var plan = new GameBuild(Name(latest, whole), ascendancy, Passives(saved, history, notes), Skills(saved, history), Gear(saved, history));
        return new(FileNameFor(latest, whole), JsonSerializer.Serialize(plan, _json), notes.Summary());
    }

    static GamePassive[] Passives(PlannerVersion[] saved, PlannerHistory history, PlannerNotes notes) => [.. history
        .LatestRuns(index => saved[index].Passives, 0, saved.Length - 1).GroupBy(run => run.Key.Id, StringComparer.Ordinal).Select(allocations =>
        {
            // A weapon-set change is a new allocation of the same node. The last allocation wins.
            var run = allocations.MaxBy(run => run.Last)!;
            notes.EarlierStretches += allocations.Count() - 1;
            return new GamePassive(run.Key.Id, run.Key.WeaponSet, history.Interval(run, 0, saved.Length - 1));
        })];

    static GameSkill[] Skills(PlannerVersion[] saved, PlannerHistory history) => [.. history
        .LatestRuns(index => saved[index].Skills.Keys, 0, saved.Length - 1).Select(run => new GameSkill(
            run.Key, history.Interval(run, 0, saved.Length - 1), [.. history
                .LatestRuns(index => saved[index].Skills[run.Key], run.First, run.Last)
                .Select(support => new GameSupport(support.Key, history.Interval(support, run.First, run.Last)))]))];

    static GameInventorySlot[] Gear(PlannerVersion[] saved, PlannerHistory history) => [.. history
        .LatestRuns(index => saved[index].Gear, 0, saved.Length - 1).Select(run => new GameInventorySlot(
            run.Key.Slot, run.Key.Text, history.Interval(run, 0, saved.Length - 1)))];

    static string Name(BuildVersion version, bool whole)
    {
        var name = PlannerParts.Clean(version.Character);
        return whole ? $"{name}: build history" : string.Create(CultureInfo.InvariantCulture, $"{name}: {version.UsedFrom.UtcDateTime:yyyy-MM-dd HH:mm} UTC");
    }

    static string FileNameFor(BuildVersion version, bool whole)
    {
        var name = UnsafeFileName().Replace(version.Character, "-").Trim('-', '_');
        if (name.Length > 48)
            name = name[..48];
        if (name.Length == 0)
            name = "character";
        var label = whole ? "history" : $"version-{version.Id.Value:N}";
        return $"exile-almanac-{name}-{label}.build";
    }

    [GeneratedRegex(@"[^A-Za-z0-9_-]+")]
    private static partial Regex UnsafeFileName();

    sealed record GameBuild(string Name, string? Ascendancy, GamePassive[] Passives, GameSkill[] Skills, GameInventorySlot[] InventorySlots);
    sealed record GamePassive(string Id, int WeaponSet, int[]? LevelInterval);
    sealed record GameSkill(string Id, int[]? LevelInterval, GameSupport[] SupportSkills);
    sealed record GameSupport(string Id, int[]? LevelInterval);
    sealed record GameInventorySlot(string InventoryId, string AdditionalText, int[]? LevelInterval);
}

/// <summary>What was omitted or simplified in the exported file.</summary>
public record BuildFileNotes(int PassivesLeftOut, int OtherAscendancyPassives, int MetaGems, int UnknownGems, int UnlinkedGems, int GearLeftOut,
    int UntimedEntries, int EarlierStretches, bool UnknownAscendancy);

sealed class PlannerNotes
{
    internal int PassivesLeftOut { get; set; }
    internal int OtherAscendancyPassives { get; set; }
    internal int MetaGems { get; set; }
    internal int UnknownGems { get; set; }
    internal int UnlinkedGems { get; set; }
    internal int GearLeftOut { get; set; }
    internal int UntimedEntries { get; set; }
    internal int EarlierStretches { get; set; }
    internal bool UnknownAscendancy { get; init; }

    internal BuildFileNotes Summary() => new(PassivesLeftOut, OtherAscendancyPassives, MetaGems, UnknownGems, UnlinkedGems, GearLeftOut,
        UntimedEntries, EarlierStretches, UnknownAscendancy);
}
