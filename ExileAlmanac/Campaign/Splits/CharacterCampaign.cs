using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Campaign.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Splits;

/// <summary>All the time one character spent in one campaign area before its first map.</summary>
/// <remarks><c>ReachedSeconds</c> is the campaign time played before the first visit; <c>LevelThen</c> the level on that arrival, or 0 when not known.</remarks>
internal sealed record TimedArea(string Id, Area Area, int ReachedSeconds, int LevelThen, DateTimeOffset EndedAt, int Seconds, int Visits, int Deaths, TimeStanding Standing)
{
    /// <summary>Gets whether the time says anything about how long the area takes. One with a death does: the death is part of what it cost.</summary>
    internal bool Comparable => Standing is TimeStanding.Counts or TimeStanding.CountedByPlayer or TimeStanding.Died;
}

/// <summary>All the time one character spent in one act, its town included.</summary>
internal sealed record TimedAct(int Act, int Seconds, bool Complete);

/// <summary>One character's campaign, cut into parts that can be compared with another's.</summary>
/// <remarks><c>LastArea</c> is the campaign area it was last seen in, towns aside.</remarks>
internal sealed record CharacterCampaign(string Character, DateTimeOffset StartedAt, bool Complete, bool ReachedMaps, Area LastArea, TimedAct[] Acts, TimedArea[] Areas)
{
    /// <summary>Picks the campaign worth comparing with. Only one seen from start to end has a total to be fastest by; without one, take the one that got furthest.</summary>
    /// <param name="earlier">The earlier campaigns.</param>
    /// <returns>The best of them, or nothing without any.</returns>
    internal static CharacterCampaign? Best(IReadOnlyCollection<CharacterCampaign> earlier) =>
        earlier.Where(campaign => campaign.Complete).MinBy(campaign => campaign.Acts.Sum(act => act.Seconds)) ?? earlier.MaxBy(campaign => campaign.Areas.Count(area => area.Comparable));

    /// <summary>Cuts up the campaign of every character.</summary>
    /// <param name="visits">The visits.</param>
    /// <param name="marks">What the player decided about times.</param>
    /// <returns>The campaigns, oldest first.</returns>
    internal static CharacterCampaign[] Build(Visit[] visits, IEnumerable<TimeMark> marks)
    {
        var marked = marks.ToDictionary(mark => mark.Id.Value);
        return [.. visits.Where(visit => visit.Character.Length > 0).GroupBy(visit => visit.Character)
            .Select(character => Build(character.Key, [.. character], marked)).OfType<CharacterCampaign>().OrderBy(campaign => campaign.StartedAt)];
    }

    static CharacterCampaign? Build(string character, Visit[] visits, Dictionary<string, TimeMark> marks)
    {
        var campaign = CampaignRun.BeforeMaps(visits);
        var current = campaign.LastOrDefault(visit => visit.Area.Kind != AreaKind.Town)?.Area;
        if (current is null)
            return null;

        // The area and act a character was last seen in may not be over, until it opens a map.
        var reachedMaps = visits.Any(visit => visit.Area.Kind == AreaKind.Map);
        var played = 0;
        var reached = new Dictionary<string, int>();
        foreach (var visit in campaign)
        {
            reached.TryAdd(visit.Area.Code, played);
            played += Seconds([visit]);
        }

        TimedArea[] areas = [.. campaign.Where(visit => visit.Area.Kind != AreaKind.Town).GroupBy(visit => visit.Area).Select(area =>
        {
            var id = $"{character}:{area.Key.Code}";
            var seconds = Seconds(area);
            var deaths = area.Sum(visit => visit.Deaths.Length);
            return new TimedArea(
                id, area.Key, reached[area.Key.Code], LevelOnArrival(area.First()), area.Max(visit => visit.LeftAt), seconds, area.Count(), deaths,
                TimeRules.Judge(seconds, deaths, reachedMaps || area.Key != current, marks.GetValueOrDefault(id)));
        })];

        // A log that begins halfway through the campaign gives only part of the first act it shows.
        TimedAct[] acts = [.. campaign.GroupBy(visit => visit.Area.Act).OrderBy(act => act.Key)
            .Select(act => new TimedAct(act.Key, Seconds(act), (reachedMaps || act.Key != current.Act) && (act.Key == 1 || act.Key != campaign[0].Area.Act)))];
        return new(character, visits[0].EnteredAt, reachedMaps && acts.All(act => act.Complete), reachedMaps, current, acts, areas);
    }

    static int LevelOnArrival(Visit visit) => visit.Levels.Length > 0 ? visit.Levels[0].Level - 1 : visit.CharacterLevel;

    static int Seconds(IEnumerable<Visit> visits) => (int)visits.Sum(visit => visit.Duration.TotalSeconds);
}
