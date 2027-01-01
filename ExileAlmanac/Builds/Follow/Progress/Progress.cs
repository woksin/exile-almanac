using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Builds.Follow.Progress;

/// <summary>How many passives in a guide stage can be placed on the tree the almanac ships.</summary>
public record StagePoints(string Title, int Passives, int Unknown);

/// <summary>What is known about the character's tree, from the most recent saved version or logged step.</summary>
public record CharacterPassives(DateTimeOffset At, bool FromLog, string TreeVersion, AllocatedPassive[] Allocated, int Passives, int Unknown);

/// <summary>A guide against the latest known tree and the latest saved gems for one character.</summary>
[ReadModel]
public record FollowProgress(string Character, FollowedBuild Build, StagePoints[] Stages, int ShownStage, int? WorkedOutStage,
    int? ChosenStage, string Class, string Ascendancy, int Level, CharacterPassives? Tree, DateTimeOffset? GemsAt, GemGroup[] Gems)
{
    /// <summary>Returns the followed build for the named character, or for the most recently played character when not named.</summary>
    public static ISubject<IEnumerable<FollowProgress>> ProgressOf(IReadModels models, string character = "") => Observe(models, character, false);

    /// <summary>Returns a guide only while a named character is playing.</summary>
    public static ISubject<IEnumerable<FollowProgress>> ProgressWhilePlaying(IReadModels models) => Observe(models, string.Empty, true);

    static ISubject<IEnumerable<FollowProgress>> Observe(IReadModels models, string character, bool whilePlaying) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), models.Observe<FollowedBuild>(), (sessions, claims, guides) =>
        {
            var play = sessions.ToArray();
            var visits = Timeline.Build(play, claims);
            var last = visits.LastOrDefault();
            var name = string.IsNullOrEmpty(character) ? last?.Character : character;
            var guide = (string.IsNullOrEmpty(name) || !claims.Any(claim => claim.Id.Value == name && !claim.Released) || (whilePlaying && (last is null || !play.Any(session => session.Id == last.SessionId && session.EndedAt is null))))
                ? null : guides.FirstOrDefault(guide => guide.Id.Value == name);
            return (Visits: visits, Guide: guide);
        }).CombineLatest(models.Observe<SessionPassiveClicks>(), models.Observe<BuildVersion>(), (play, clicks, versions) =>
            play.Guide is { } guide ? (IEnumerable<FollowProgress>)[Of(guide, play.Visits, clicks, versions)] : []).AsLiveQuery();

    internal static FollowProgress Of(FollowedBuild guide, Visit[] visits, IEnumerable<SessionPassiveClicks> clicks, IEnumerable<BuildVersion> versions)
    {
        var character = guide.Id.Value;
        var saved = versions.Where(version => version.Character == character).ToArray();
        var latest = saved.MaxBy(version => (version.UsedFrom, version.SavedAt));
        var log = TreeReplay.Of(character, visits, clicks, saved);
        var snapshot = LatestTree(latest, log);
        var stages = guide.Guide.Stages.Select(stage =>
        {
            var (points, unknown) = CharacterTree.Points(stage.Passives);
            return new StagePoints(stage.Title, points, unknown);
        }).ToArray();
        var workedOut = WorkOut(stages, snapshot?.Passives);
        var chosen = guide.Chosen?.Locate(guide.Guide);
        var shown = chosen is >= 0 ? chosen.Value : guide.Chosen is null ? workedOut ?? 0 : 0;
        var level = visits.LastOrDefault(visit => visit.Character == character)?.CharacterLevel ?? 0;
        return new(character, guide, stages, shown, workedOut, chosen is >= 0 ? chosen : null, log.Class, log.Ascendancy,
            level > 0 ? level : latest?.Build.Level ?? 0, snapshot, latest?.UsedFrom, latest?.Build.Skills ?? []);
    }

    static CharacterPassives? LatestTree(BuildVersion? latest, LoggedTree log)
    {
        var step = log.Steps.LastOrDefault();
        var version = latest?.Build.TreeVersion ?? string.Empty;
        if (step is { VersionId: var id } && id == Guid.Empty)
        {
            var (points, unknown) = CharacterTree.Points(step.Passives);
            return new(step.At, true, version, step.Passives, points, unknown);
        }
        if (latest is null)
            return null;
        var (spent, unplaced) = CharacterTree.Points(latest.Build.Passives);
        return new(latest.UsedFrom, false, version, latest.Build.Passives, spent, unplaced);
    }

    internal static int? WorkOut(StagePoints[] stages, int? passives)
    {
        if (passives is null || stages.Length == 0)
            return null;
        var ahead = Array.FindIndex(stages, stage => stage.Passives > passives);
        return ahead < 0 ? stages.Length - 1 : ahead;
    }
}
