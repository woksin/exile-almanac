using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Deaths.Explaining;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Deaths.Stories;

/// <summary>What the player did right after dying.</summary>
public enum NextStep
{
    Unknown = 0,
    CarriedOn = 1,
    WentBackIn = 2,
    WentToSafety = 3,
    WentElsewhere = 4,
    StoppedPlaying = 5
}

/// <summary>What the player wrote about a death.</summary>
/// <param name="Id">The death.</param>
/// <param name="Cause">What killed them.</param>
/// <param name="Lesson">What to do differently, or empty.</param>
[ReadModel]
public record DeathExplanation(DeathId Id, string Cause, string Lesson)
{
    public static DeathExplanation Reduce(DeathExplained explained, DeathExplanation? current, EventContext context) => new(context.EventSourceId.Value, explained.Cause, explained.Lesson);
}

/// <summary>One death, what led up to it and what it cost.</summary>
/// <param name="Id">The death.</param>
/// <param name="At">When.</param>
/// <param name="SessionId">The session it happened in.</param>
/// <param name="AreaName">Where.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="AreaLevel">The area's monster level.</param>
/// <param name="Character">Who died.</param>
/// <param name="CharacterLevel">The character's level at that moment, or 0 when not known.</param>
/// <param name="SecondsInArea">Time since entering the area.</param>
/// <param name="SecondsInSession">Time since the session's first area.</param>
/// <param name="EarlierHere">Deaths this character already had there.</param>
/// <param name="EarlierHereByOthers">Deaths the player's other characters already had there.</param>
/// <param name="SecondsSinceDeath">Time since the death before it in the same session.</param>
/// <param name="SecondsSinceLevel">Time this character had been played since its last level.</param>
/// <param name="SecondsToNextLevel">Time this character was played before its next level, once it has one.</param>
/// <param name="LevelBeforeSeconds">Time played for the level before, to compare with.</param>
/// <param name="Next">What the player did next.</param>
/// <param name="NextAreaName">The area entered next in that session, or empty.</param>
/// <param name="BackAfterSeconds">Time from the death until the player was back in, when they went back that session.</param>
/// <param name="Cause">What killed the player, in their own words, or empty.</param>
/// <param name="Lesson">What they want to do differently, or empty.</param>
[ReadModel]
public record DeathStory(
    string Id, DateTimeOffset At, Guid SessionId, string AreaName, AreaKind Kind, int AreaLevel, string Character, int CharacterLevel,
    int SecondsInArea, int SecondsInSession, int EarlierHere, int EarlierHereByOthers, int? SecondsSinceDeath,
    int? SecondsSinceLevel, int? SecondsToNextLevel, int? LevelBeforeSeconds, NextStep Next, string NextAreaName, int? BackAfterSeconds, string Cause, string Lesson)
{
    // The log does not say when a character is revived in the same area. Staying on this long means it was; five
    // minutes on the last screen of a session still counts as stopping. Both are the almanac's own cut-offs.
    static readonly TimeSpan _revived = TimeSpan.FromMinutes(1);
    static readonly TimeSpan _lastScreen = TimeSpan.FromMinutes(5);

    /// <summary>Every death, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The deaths, again after every change.</returns>
    public static ISubject<IEnumerable<DeathStory>> EveryDeath(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<DeathExplanation>(), Build).AsLiveQuery();

    internal static IEnumerable<DeathStory> Build(Visit[] visits, IEnumerable<DeathExplanation> explanations)
    {
        var explained = explanations.ToDictionary(explanation => explanation.Id.Value);
        var characters = visits.GroupBy(visit => visit.Character).ToDictionary(character => character.Key, character => character.ToArray());
        var deaths = new List<DeathStory>();
        foreach (var session in visits.GroupBy(visit => visit.SessionId.Value))
        {
            Visit[] stays = [.. session];
            DateTimeOffset? last = null;
            for (var index = 0; index < stays.Length; index++)
            {
                foreach (var at in stays[index].Deaths)
                {
                    var story = Tell(stays, index, at, last, characters[stays[index].Character], ReferenceEquals(stays[index], visits[^1]));
                    var words = explained.GetValueOrDefault(story.Id);
                    DeathStory[] earlier = [.. deaths.Where(death => death.AreaName == story.AreaName)];
                    deaths.Add(story with
                    {
                        EarlierHere = earlier.Count(death => death.Character == story.Character),
                        EarlierHereByOthers = earlier.Count(death => death.Character != story.Character),
                        Cause = words?.Cause ?? string.Empty,
                        Lesson = words?.Lesson ?? string.Empty
                    });
                    last = at;
                }
            }
        }
        return [.. deaths.OrderByDescending(death => death.At)];
    }

    static DeathStory Tell(Visit[] session, int index, DateTimeOffset at, DateTimeOffset? lastDeath, Visit[] played, bool latest)
    {
        var visit = session[index];
        LevelGained[] levels = [.. played.SelectMany(stay => stay.Levels)];
        var last = Array.FindLastIndex(levels, level => level.At <= at);
        var next = Array.Find(levels, level => level.At > at);
        var (step, back) = AfterDeath(session, index, at, latest);
        return new(
            DeathId.For(visit.Character, at).Value, at, visit.SessionId.Value, visit.Area.Name, visit.Area.Kind, visit.AreaLevel, visit.Character, visit.LevelAt(at),
            (int)(at - visit.EnteredAt).TotalSeconds, (int)(at - session[0].EnteredAt).TotalSeconds, 0, 0, lastDeath is null ? null : (int)(at - lastDeath.Value).TotalSeconds,
            last < 0 ? null : Played(played, levels[last].At, at), next is null ? null : Played(played, at, next.At),
            last < 1 ? null : Played(played, levels[last - 1].At, levels[last].At),
            step, index + 1 < session.Length ? session[index + 1].Area.Name : string.Empty, back, string.Empty, string.Empty);
    }

    static (NextStep Step, int? BackAfter) AfterDeath(Visit[] session, int index, DateTimeOffset at, bool latest)
    {
        var visit = session[index];
        var stayed = visit.LeftAt - at;
        var ends = index + 1 == session.Length;
        if (visit.Deaths.Any(other => other > at) || stayed >= (ends ? _lastScreen : _revived))
            return (NextStep.CarriedOn, null);
        if (ends)
            return (latest && stayed == TimeSpan.Zero ? NextStep.Unknown : NextStep.StoppedPlaying, null);

        // The same map with another seed is another waystone; a campaign area is the same place however it was loaded.
        var back = session.Skip(index + 1).FirstOrDefault(stay => stay.Area.Code == visit.Area.Code && (stay.Instance == visit.Instance || visit.Area.Kind != AreaKind.Map));
        var step = ReferenceEquals(back, session[index + 1]) ? NextStep.WentBackIn
            : session[index + 1].Area.Kind is AreaKind.Town or AreaKind.Hideout ? NextStep.WentToSafety : NextStep.WentElsewhere;
        return (step, back is null ? null : (int)(back.EnteredAt - at).TotalSeconds);
    }

    static int Played(Visit[] visits, DateTimeOffset from, DateTimeOffset to) => (int)visits
        .Where(visit => visit.LeftAt > from && visit.EnteredAt < to)
        .Sum(visit => ((visit.LeftAt < to ? visit.LeftAt : to) - (visit.EnteredAt > from ? visit.EnteredAt : from)).TotalSeconds);
}
