using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Listing;

/// <summary>One act of one character's campaign.</summary>
/// <param name="Act">The act.</param>
/// <param name="Seconds">Time played in it, with its town.</param>
/// <param name="Deaths">Deaths in it.</param>
/// <param name="LevelAtEnd">The character's level when last leaving it.</param>
public record ActSplit(int Act, int Seconds, int Deaths, int LevelAtEnd);

/// <summary>Time one character spent in one campaign area.</summary>
/// <param name="Code">The area.</param>
/// <param name="Name">Its name.</param>
/// <param name="Act">Its act.</param>
/// <param name="Seconds">Time spent there.</param>
/// <param name="Visits">How many times it was entered.</param>
/// <param name="Deaths">Deaths there.</param>
public record AreaSplit(string Code, string Name, int Act, int Seconds, int Visits, int Deaths);

/// <summary>A permanent reward one character has received.</summary>
/// <param name="AreaCode">Where.</param>
/// <param name="AreaName">The area's name.</param>
/// <param name="Act">The act, or 0 outside the campaign.</param>
/// <param name="Text">The reward, as the game words it.</param>
public record CampaignReward(string AreaCode, string AreaName, int Act, string Text);

/// <summary>One character's way through the campaign, up to its first map.</summary>
/// <param name="Id">The character.</param>
/// <param name="StartedAt">When it was first seen.</param>
/// <param name="ReachedMaps">Whether it has entered a map.</param>
/// <param name="Seconds">Time played in the campaign.</param>
/// <param name="Acts">Each act that was entered, in order.</param>
/// <param name="Areas">Each area that was entered, in the order of the first visit.</param>
/// <param name="Rewards">Permanent rewards the log mentioned.</param>
[ReadModel]
public record CampaignRun(string Id, DateTimeOffset StartedAt, bool ReachedMaps, int Seconds, ActSplit[] Acts, AreaSplit[] Areas, CampaignReward[] Rewards)
{
    /// <summary>The campaign of every claimed character, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The campaigns, again after every change.</returns>
    public static ISubject<IEnumerable<CampaignRun>> CampaignRuns(IReadModels models) =>
        Timeline.Observe(models).Select(Build).AsLiveQuery();

    internal static IEnumerable<CampaignRun> Build(Visit[] visits) =>
        [.. visits.Where(visit => visit.Character.Length > 0).GroupBy(visit => visit.Character)
            .Select(character => Build(character.Key, [.. character])).Where(run => run.Acts.Length > 0).OrderByDescending(run => run.StartedAt)];

    /// <summary>One character's campaign visits. Going back to an act after reaching maps is no longer part of the campaign.</summary>
    /// <param name="visits">The character's visits.</param>
    /// <returns>Those in an act, up to the first map.</returns>
    internal static Visit[] BeforeMaps(Visit[] visits) =>
        [.. visits.TakeWhile(visit => visit.Area.Kind != AreaKind.Map).Where(visit => visit.Area is { Act: > 0, Kind: AreaKind.Campaign or AreaKind.Town or AreaKind.Trial })];

    static CampaignRun Build(string character, Visit[] visits)
    {
        var campaign = BeforeMaps(visits);
        ActSplit[] acts = [.. campaign.GroupBy(visit => visit.Area.Act).OrderBy(act => act.Key)
            .Select(act => new ActSplit(act.Key, TimeIn(act), act.Sum(visit => visit.Deaths.Length), act.Max(visit => visit.CharacterLevel)))];
        return new(
            character, visits[0].EnteredAt, visits.Any(visit => visit.Area.Kind == AreaKind.Map), acts.Sum(act => act.Seconds), acts,
            [.. campaign.GroupBy(visit => visit.Area).Select(area => new AreaSplit(area.Key.Code, area.Key.Name, area.Key.Act, TimeIn(area), area.Count(), area.Sum(visit => visit.Deaths.Length)))],
            [.. visits.SelectMany(visit => visit.Rewards.Select(reward => new CampaignReward(visit.Area.Code, visit.Area.Name, visit.Area.Act, RewardText.Plain(reward))))]);
    }

    static int TimeIn(IEnumerable<Visit> visits) => (int)visits.Sum(visit => visit.Duration.TotalSeconds);
}
