using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Splits;

/// <summary>One act against the player's earlier characters. Whole acts are compared as they were, deaths and towns included.</summary>
/// <param name="Act">The act.</param>
/// <param name="Seconds">This character's time.</param>
/// <param name="Complete">Whether all of it was seen: the character moved on, and the log did not begin in the middle of it.</param>
/// <param name="BestSeconds">The best earlier character's time.</param>
/// <param name="MedianSeconds">The middle time of the earlier characters.</param>
public record ActComparison(int Act, int Seconds, bool Complete, int? BestSeconds, int? MedianSeconds);

/// <summary>One area against the player's earlier characters.</summary>
/// <param name="Id">The timed run, for counting it or leaving it out.</param>
/// <param name="Name">The area.</param>
/// <param name="Act">Its act.</param>
/// <param name="Seconds">This character's time, all visits together.</param>
/// <param name="Visits">How many times it was entered.</param>
/// <param name="Deaths">Deaths there.</param>
/// <param name="Standing">Whether the time may be a best.</param>
/// <param name="BestSeconds">The best earlier character's time.</param>
/// <param name="MedianSeconds">The middle time of the earlier characters.</param>
/// <param name="ChangeSeconds">Time lost to the best earlier character here; below zero is gained.</param>
/// <param name="RunningSeconds">The same, added up over the areas so far.</param>
/// <param name="FastestSeconds">The fastest time any character has here, this one included.</param>
public record AreaComparison(
    string Id, string Name, int Act, int Seconds, int Visits, int Deaths, TimeStanding Standing, int? BestSeconds, int? MedianSeconds, int? ChangeSeconds, int? RunningSeconds, int? FastestSeconds);

/// <summary>One character's campaign against the player's own earlier characters.</summary>
/// <param name="Id">The character.</param>
/// <param name="StartedAt">When it was first seen.</param>
/// <param name="EarlierCharacters">How many campaigns came before it.</param>
/// <param name="BestCharacter">The best of those, or empty.</param>
/// <param name="BestComplete">Whether the best one is known from the first act to the first map.</param>
/// <param name="Acts">Act by act.</param>
/// <param name="Areas">Area by area, in the order they were entered.</param>
/// <param name="Parts">How many areas the two sums cover.</param>
/// <param name="PartsSeconds">This character's time in those areas.</param>
/// <param name="FastestPartsSeconds">The sum of the player's best parts: the fastest time any character has in each.</param>
[ReadModel]
public record CampaignSplits(
    string Id, DateTimeOffset StartedAt, int EarlierCharacters, string BestCharacter, bool BestComplete, ActComparison[] Acts, AreaComparison[] Areas,
    int Parts, int PartsSeconds, int FastestPartsSeconds)
{
    /// <summary>The splits of every character, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The splits, again after every change.</returns>
    public static ISubject<IEnumerable<CampaignSplits>> SplitsPerCharacter(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<TimeMark>(), Build).AsLiveQuery();

    internal static IEnumerable<CampaignSplits> Build(Visit[] visits, IEnumerable<TimeMark> marks)
    {
        var campaigns = CharacterCampaign.Build(visits, marks);
        var fastest = campaigns.SelectMany(campaign => campaign.Areas).Where(area => area.Standing.MayBeBest())
            .GroupBy(area => area.Area.Code).ToDictionary(area => area.Key, area => area.Min(time => time.Seconds));
        return [.. campaigns.Select((campaign, index) => Compare(campaign, campaigns[..index], fastest)).Reverse()];
    }

    static CampaignSplits Compare(CharacterCampaign campaign, CharacterCampaign[] earlier, Dictionary<string, int> fastest)
    {
        // Only a campaign seen from start to end has a total to be fastest by. Without one, take the one that got furthest.
        var best = earlier.Where(other => other.Complete).MinBy(other => other.Acts.Sum(act => act.Seconds)) ?? earlier.MaxBy(other => other.Areas.Count(area => area.Comparable));
        var running = 0;
        var areas = campaign.Areas.Select(area =>
        {
            var reference = Time(best, area);
            int? change = area.Comparable && reference is not null ? area.Seconds - reference : null;
            running += change ?? 0;
            return new AreaComparison(
                area.Id, area.Area.Name, area.Area.Act, area.Seconds, area.Visits, area.Deaths, area.Standing, reference,
                TimeRules.Median(earlier.Select(other => Time(other, area)).OfType<int>()), change, change is null ? null : running,
                fastest.TryGetValue(area.Area.Code, out var seconds) ? seconds : null);
        }).ToArray();
        TimedArea[] parts = [.. campaign.Areas.Where(area => area.Comparable && fastest.ContainsKey(area.Area.Code))];
        return new(
            campaign.Character, campaign.StartedAt, earlier.Length, best?.Character ?? string.Empty, best?.Complete ?? false,
            [.. campaign.Acts.Select(act => new ActComparison(
                act.Act, act.Seconds, act.Complete, Time(best, act), TimeRules.Median(earlier.Select(other => Time(other, act)).OfType<int>())))],
            areas, parts.Length, parts.Sum(area => area.Seconds), parts.Sum(area => fastest[area.Area.Code]));
    }

    static int? Time(CharacterCampaign? campaign, TimedArea area) => campaign?.Areas.FirstOrDefault(other => other.Area.Code == area.Area.Code && other.Comparable)?.Seconds;

    static int? Time(CharacterCampaign? campaign, TimedAct act) => campaign?.Acts.FirstOrDefault(other => other.Act == act.Act && other.Complete)?.Seconds;
}
