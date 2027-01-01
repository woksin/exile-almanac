using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Campaign.Rewards.Checking;
using ExileAlmanac.Campaign.Splits;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Levelling.Guiding;

/// <summary>How far the current character is with an area of an earlier character's way.</summary>
public enum AreaProgress
{
    /// <summary>Not entered, and nothing after it either.</summary>
    Ahead = 0,

    /// <summary>Not entered, but an area that came later on that way was.</summary>
    Skipped = 1,

    /// <summary>Entered.</summary>
    Entered = 2,

    /// <summary>Where the character was last seen, towns aside.</summary>
    Here = 3
}

/// <summary>One character's first arrival in an area.</summary>
/// <param name="Seconds">Campaign time played before it.</param>
/// <param name="Level">The level then, or 0 when not known.</param>
public record Arrival(int Seconds, int Level);

/// <summary>An area on the way an earlier character went.</summary>
/// <param name="Code">The area.</param>
/// <param name="Name">Its name.</param>
/// <param name="Act">Its act.</param>
/// <param name="Reached">When the earlier character first came there.</param>
/// <param name="Seconds">Time it spent there, all visits together.</param>
/// <param name="Visits">How many times it went in.</param>
/// <param name="Deaths">Its deaths there.</param>
/// <param name="OpenRewards">Permanent rewards still open for the current character.</param>
/// <param name="Progress">How far the current character is with it.</param>
/// <param name="ReachedNow">When the current character first came there, if it has.</param>
public record GuideArea(string Code, string Name, int Act, Arrival Reached, int Seconds, int Visits, int Deaths, GuideReward[] OpenRewards, AreaProgress Progress, Arrival? ReachedNow);

/// <summary>The way one earlier character went.</summary>
/// <param name="Character">The earlier character.</param>
/// <param name="ReachedMaps">Whether it got to maps.</param>
/// <param name="Areas">The areas in the order it first entered them.</param>
/// <param name="NextCode">The area to go to next, or empty when that way has nothing more.</param>
/// <param name="OnlyNow">Areas the current character entered and the earlier one never did.</param>
public record GuideRoute(string Character, bool ReachedMaps, GuideArea[] Areas, string NextCode, string[] OnlyNow);

/// <summary>A checklist reward to look for while levelling.</summary>
public record GuideReward(string Id, string AreaName, string Text);

/// <summary>The character played last, against each earlier one.</summary>
/// <param name="Id">The character.</param>
/// <param name="ReachedMaps">Whether it got to maps, which ends the guide.</param>
/// <param name="AreaCode">The campaign area it was last seen in, towns aside.</param>
/// <param name="AreaName">Its name.</param>
/// <param name="Routes">The ways of earlier characters: the one to compare with by default first, then the newest first.</param>
/// <param name="NearbyRewards">Open rewards in the current area and the next act.</param>
[ReadModel]
public record LevellingGuide(string Id, bool ReachedMaps, string AreaCode, string AreaName, GuideRoute[] Routes, GuideReward[] NearbyRewards)
{
    /// <summary>The guide for the character played last; empty until one has played the campaign.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<LevellingGuide>> CurrentGuide(IReadModels models) =>
        RewardPlay.Observe(models).CombineLatest(models.Observe<TimeMark>(),
            (play, marks) => Build(play.Visits, marks, play.Checklists)).AsLiveQuery();

    internal static IEnumerable<LevellingGuide> Build(Visit[] visits, IEnumerable<TimeMark> marks, RewardChecklist[]? checklists = null)
    {
        var campaigns = CharacterCampaign.Build(visits, marks);
        var own = campaigns.Select(campaign => campaign.Character).ToHashSet();
        var played = visits.LastOrDefault(visit => own.Contains(visit.Character))?.Character;
        if (played is null)
            return [];

        var current = campaigns.Single(campaign => campaign.Character == played);
        CharacterCampaign[] earlier = [.. campaigns.TakeWhile(campaign => campaign != current)];
        var best = CharacterCampaign.Best(earlier);
        RewardRow[] open = [.. (checklists?.FirstOrDefault(checklist => checklist.Id == played)?.Rows ?? []).Where(row => row.State != RewardState.Taken)];
        var here = visits.Last(visit => visit.Character == played).Area;
        return
        [
            new(
                current.Character, current.ReachedMaps, current.LastArea.Code, current.LastArea.Name,
                [.. earlier.Reverse().OrderByDescending(campaign => campaign == best).Select(campaign => Follow(campaign, current, open))],
                [.. open.Where(row => row.AreaCode == here.Code || row.Act == (here.Act > 0 ? here.Act : current.LastArea.Act) + 1).Select(ToGuideReward)])
        ];
    }

    static GuideRoute Follow(CharacterCampaign earlier, CharacterCampaign current, RewardRow[] open)
    {
        var entered = current.Areas.ToDictionary(area => area.Area.Code);
        var furthest = Array.FindLastIndex(earlier.Areas, area => entered.ContainsKey(area.Area.Code));
        var onWay = earlier.Areas.Select(area => area.Area.Code).ToHashSet();
        return new(
            earlier.Character, earlier.ReachedMaps,
            [.. earlier.Areas.Select((area, index) =>
            {
                var now = entered.GetValueOrDefault(area.Area.Code);
                var progress = now is null ? (index < furthest ? AreaProgress.Skipped : AreaProgress.Ahead)
                    : !current.ReachedMaps && area.Area == current.LastArea ? AreaProgress.Here : AreaProgress.Entered;
                return new GuideArea(
                    area.Area.Code, area.Area.Name, area.Area.Act, new(area.ReachedSeconds, area.LevelThen), area.Seconds, area.Visits, area.Deaths,
                    [.. open.Where(reward => reward.AreaCode == area.Area.Code).Select(ToGuideReward)],
                    progress, now is null ? null : new(now.ReachedSeconds, now.LevelThen));
            })],
            Next(earlier, current, entered),
            [.. current.Areas.Where(area => !onWay.Contains(area.Area.Code)).Select(area => area.Area.Name)]);
    }

    static string Next(CharacterCampaign earlier, CharacterCampaign current, Dictionary<string, TimedArea> entered)
    {
        if (current.ReachedMaps)
            return string.Empty;

        // Somewhere the earlier character never was, carry on from the last place both have been.
        // An area just entered has lasted no time yet, so it ends when the one before it did.
        var last = current.Areas.OrderByDescending(area => area.EndedAt).ThenByDescending(area => area.Area == current.LastArea)
            .Select(area => Array.FindIndex(earlier.Areas, other => other.Area.Code == area.Area.Code)).Where(index => index >= 0)
            .DefaultIfEmpty(-1).First();
        return earlier.Areas.Skip(last + 1).FirstOrDefault(area => !entered.ContainsKey(area.Area.Code))?.Area.Code ?? string.Empty;
    }

    static GuideReward ToGuideReward(RewardRow row) => new(row.Id, row.AreaName, row.Gives ?? row.How);
}
