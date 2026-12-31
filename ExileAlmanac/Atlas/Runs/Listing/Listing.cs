using System.Globalization;
using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Noting;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Runs.Listing;

/// <summary>What the player noted about a run.</summary>
/// <param name="Id">The run.</param>
/// <param name="YieldDivine">What it gave.</param>
/// <param name="Text">The note.</param>
[ReadModel]
public record RunNote(MapRunId Id, double YieldDivine, string Text)
{
    public static RunNote Reduce(RunNoted noted, RunNote? current, EventContext context) => new(context.EventSourceId.Value, noted.YieldDivine, noted.Note);
}

/// <summary>One map from first portal to last.</summary>
/// <param name="Id">The run.</param>
/// <param name="AreaCode">The map's code.</param>
/// <param name="AreaName">The map.</param>
/// <param name="AreaLevel">Its monster level.</param>
/// <param name="Character">Who ran it.</param>
/// <param name="StartedAt">When it was first entered.</param>
/// <param name="EndedAt">When it was last left.</param>
/// <param name="Seconds">Time spent inside.</param>
/// <param name="Entries">How many times it was entered.</param>
/// <param name="Deaths">Deaths inside.</param>
/// <param name="Levels">Levels gained inside.</param>
/// <param name="StrategyId">The strategy that was running, or an empty identifier.</param>
/// <param name="Strategy">That strategy's name, or empty.</param>
/// <param name="HasYield">Whether the player noted what it gave.</param>
/// <param name="YieldDivine">What it gave.</param>
/// <param name="Note">The player's note.</param>
/// <param name="Standing">Whether its time counts towards the player's bests.</param>
[ReadModel]
public record MapRun(
    string Id, string AreaCode, string AreaName, int AreaLevel, string Character, DateTimeOffset StartedAt, DateTimeOffset EndedAt, int Seconds, int Entries,
    int Deaths, int Levels, Guid StrategyId, string Strategy, bool HasYield, double YieldDivine, string Note, TimeStanding Standing)
{
    /// <summary>Every map run, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The runs, again after every change.</returns>
    public static ISubject<IEnumerable<MapRun>> AllRuns(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<RunNote>(), models.Observe<Strategy>(), models.Observe<TimeMark>(), Build).AsLiveQuery();

    internal static IEnumerable<MapRun> Build(Visit[] visits, IEnumerable<RunNote> notes, IEnumerable<Strategy> strategies, IEnumerable<TimeMark> marks)
    {
        Strategy[] all = [.. strategies];
        var noted = notes.ToDictionary(note => note.Id.Value);
        var marked = marks.ToDictionary(mark => mark.Id.Value);
        return [.. visits.Where(visit => visit.Area.Kind == AreaKind.Map).GroupBy(Identify).Select(run =>
        {
            Visit[] stays = [.. run];
            var note = noted.GetValueOrDefault(run.Key);
            var seconds = (int)stays.Sum(stay => stay.Duration.TotalSeconds);
            var deaths = stays.Sum(stay => stay.Deaths.Length);
            var strategy = Strategies.Listing.Strategy.RunningAt(all, stays[0].EnteredAt);
            return new MapRun(
                run.Key, stays[0].Area.Code, stays[0].Area.Name, stays[0].AreaLevel, stays[^1].Character, stays[0].EnteredAt, stays[^1].LeftAt,
                seconds, stays.Length, deaths, stays.Sum(stay => stay.Levels.Length),
                strategy?.Id.Value ?? Guid.Empty, strategy?.Name ?? string.Empty, note is not null, note?.YieldDivine ?? 0, note?.Text ?? string.Empty,
                TimeRules.Judge(seconds, deaths, !ReferenceEquals(stays[^1], visits[^1]), marked.GetValueOrDefault(run.Key)));
        }).OrderByDescending(run => run.StartedAt)];
    }

    // Without a seed the log cannot tell a new instance from a return, so count every stay as its own run.
    internal static string Identify(Visit visit) => string.Create(CultureInfo.InvariantCulture, $"{visit.Area.Code}:{(visit.Instance != 0 ? visit.Instance : visit.EnteredAt.ToUnixTimeSeconds())}");
}
