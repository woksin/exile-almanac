using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Builds.Comparing;

/// <summary>What the log says about a character's play in a stretch of time.</summary>
/// <param name="LevelAtStart">The level when it began, or 0 when not known.</param>
/// <param name="LevelAtEnd">The level when it ended, or 0 when not known.</param>
/// <param name="PlayedSeconds">Time played.</param>
/// <param name="AssumedSeconds">The part of it where the log did not name the character, so the almanac guessed.</param>
/// <param name="SecondsOutsideCampaign">Time played outside the campaign, so with hideout and town, which maps per hour is measured over.</param>
/// <param name="Maps">How many maps were begun.</param>
/// <param name="Deaths">How many deaths.</param>
public record PlayPeriod(int LevelAtStart, int LevelAtEnd, int PlayedSeconds, int AssumedSeconds, int SecondsOutsideCampaign, int Maps, int Deaths)
{
    internal static PlayPeriod Between(Visit[] visits, MapRun[] runs, DateTimeOffset from, DateTimeOffset until)
    {
        // A version can start in the middle of a stay, so count only the part inside.
        var stays = visits.Select(visit => (Visit: visit, Seconds: ((visit.LeftAt < until ? visit.LeftAt : until) - (visit.EnteredAt > from ? visit.EnteredAt : from)).TotalSeconds))
            .Where(stay => stay.Seconds > 0).ToArray();
        return new(
            LevelAt(visits, from), LevelAt(visits, until), (int)stays.Sum(stay => stay.Seconds),
            (int)stays.Where(stay => stay.Visit.CharacterAssumed).Sum(stay => stay.Seconds),
            (int)stays.Where(stay => stay.Visit.Area.Kind != AreaKind.Campaign).Sum(stay => stay.Seconds),
            runs.Count(run => run.StartedAt >= from && run.StartedAt < until),
            visits.SelectMany(visit => visit.Deaths).Count(death => death >= from && death < until));
    }

    static int LevelAt(Visit[] visits, DateTimeOffset at) => visits.SelectMany(visit => visit.Levels).LastOrDefault(level => level.At < at)?.Level ?? 0;
}

/// <summary>A version of a build on its character's timeline, with what changed and what was played around it.</summary>
/// <param name="Id">The version.</param>
/// <param name="Note">What the player changed and why, or empty.</param>
/// <param name="UsedFrom">When the character began to play like this.</param>
/// <param name="UsedUntil">When the next version began, or nothing for the latest.</param>
/// <param name="Level">The level in the code.</param>
/// <param name="Class">The class.</param>
/// <param name="Ascendancy">The ascendancy, or empty.</param>
/// <param name="MainSkill">The skill the damage numbers are about, or empty.</param>
/// <param name="Changes">What changed since the version before, or nothing for the first.</param>
/// <param name="Before">Play with the version before, or before the first version.</param>
/// <param name="After">Play with this version.</param>
[ReadModel]
public record BuildStep(
    Guid Id, string Note, DateTimeOffset UsedFrom, DateTimeOffset? UsedUntil, int Level, string Class, string Ascendancy, string MainSkill,
    BuildChanges? Changes, PlayPeriod Before, PlayPeriod After)
{
    /// <summary>The versions of a character's build, newest first.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The versions, again after every change.</returns>
    public static ISubject<IEnumerable<BuildStep>> StepsOfCharacter(string character, IReadModels models) =>
        models.Observe<BuildVersion>().CombineLatest(Timeline.Observe(models), (versions, visits) => Build(character, versions, visits)).AsLiveQuery();

    internal static IEnumerable<BuildStep> Build(string character, IEnumerable<BuildVersion> versions, Visit[] visits)
    {
        BuildVersion[] own = [.. versions.Where(version => version.Character == character).OrderBy(version => version.UsedFrom).ThenBy(version => version.SavedAt)];
        Visit[] played = [.. visits.Where(visit => visit.Character == character)];
        MapRun[] runs = [.. MapRun.Build(played, [], [], [])];
        PlayPeriod[] periods = [.. Enumerable.Range(0, own.Length + 1).Select(index => PlayPeriod.Between(
            played, runs, index == 0 ? DateTimeOffset.MinValue : own[index - 1].UsedFrom, index == own.Length ? DateTimeOffset.MaxValue : own[index].UsedFrom))];
        return [.. own.Select((version, index) => new BuildStep(
            version.Id.Value, version.Note, version.UsedFrom, index + 1 < own.Length ? own[index + 1].UsedFrom : null,
            version.Build.Level, version.Build.Class, version.Build.Ascendancy, version.Build.MainSkill,
            index == 0 ? null : BuildChanges.Between(own[index - 1].Build, version.Build), periods[index], periods[index + 1])).Reverse()];
    }
}
