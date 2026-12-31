using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Waystones.Correcting;
using ExileAlmanac.Atlas.Waystones.Opening;
using ExileAlmanac.Atlas.Waystones.TakingBack;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Waystones.Opened;

/// <summary>A waystone the player said they were opening.</summary>
[ReadModel]
public record OpenedWaystone(
    OpenedWaystoneId Id, string Name, string Rarity, int Tier, bool Corrupted, bool Unidentified, string[] Properties, string[] Modifiers,
    DateTimeOffset OpenedAt, string? PickedRun, DateTimeOffset? PickedAt)
{
    public static OpenedWaystone Reduce(WaystoneOpened opened, OpenedWaystone? current, EventContext context) => new(
        Guid.Parse(context.EventSourceId.Value), opened.Name, opened.Rarity, opened.Tier, opened.Corrupted, opened.Unidentified,
        opened.Properties, opened.Modifiers, opened.OpenedAt, null, null);

    public static OpenedWaystone? Reduce(WaystoneRunCorrected corrected, OpenedWaystone? current) =>
        current is null ? null : current with { PickedRun = corrected.RunId, PickedAt = corrected.CorrectedAt };

    public static OpenedWaystone? Reduce(WaystoneOpenedByMistake mistake, OpenedWaystone? current) => null;
}

/// <summary>What became of a waystone.</summary>
public enum WaystoneFate
{
    Unknown = 0,

    /// <summary>No map has been opened since.</summary>
    Waiting = 1,

    /// <summary>It belongs to a map run.</summary>
    Matched = 2,

    /// <summary>Another waystone counts for the map that followed.</summary>
    NotUsed = 3,

    /// <summary>No map was opened soon enough after it.</summary>
    NoMap = 4
}

/// <summary>A waystone and the map run it opened.</summary>
/// <param name="Id">The waystone.</param>
/// <param name="Name">Its name.</param>
/// <param name="Rarity">Its rarity.</param>
/// <param name="Tier">Its tier, or 0 when the text did not say.</param>
/// <param name="Unidentified">Whether its modifiers were hidden.</param>
/// <param name="Modifiers">Its modifiers.</param>
/// <param name="OpenedAt">When the player said they were opening it.</param>
/// <param name="LatestStart">The last moment a map can start and still be taken as its map.</param>
/// <param name="Fate">What became of it.</param>
/// <param name="Picked">Whether the player chose the run.</param>
/// <param name="RunId">The run, or empty.</param>
/// <param name="MapName">The run's map, or empty.</param>
[ReadModel]
public record WaystoneUse(
    Guid Id, string Name, string Rarity, int Tier, bool Unidentified, string[] Modifiers, DateTimeOffset OpenedAt, DateTimeOffset LatestStart,
    WaystoneFate Fate, bool Picked, string RunId, string MapName)
{
    /// <summary>How long after a waystone its map may start. The almanac's own choice: time to sort a stash tab, not to play another evening.</summary>
    internal static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    /// <summary>Every waystone the player opened, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The waystones, again after every change.</returns>
    public static ISubject<IEnumerable<WaystoneUse>> WaystonesOpened(IReadModels models) =>
        Observe(models, (uses, _) => (IEnumerable<WaystoneUse>)[.. uses.OrderByDescending(use => use.OpenedAt)]).AsLiveQuery();

    internal static IObservable<T> Observe<T>(IReadModels models, Func<WaystoneUse[], MapRun[], T> build) =>
        Timeline.Observe(models).CombineLatest(models.Observe<RunNote>(), models.Observe<TimeMark>(), models.Observe<OpenedWaystone>(), (visits, notes, marks, waystones) =>
        {
            MapRun[] runs = [.. MapRun.Build(visits, notes, [], marks)];
            return build(Match(waystones, runs), runs);
        });

    /// <summary>
    /// Gives each waystone the first new map run after it. A run the player picked for a waystone is settled first, and the
    /// latest pick wins. Coming back through a portal starts no new run, so it takes no waystone.
    /// </summary>
    /// <param name="waystones">The waystones.</param>
    /// <param name="runs">The map runs.</param>
    /// <returns>What became of each.</returns>
    internal static WaystoneUse[] Match(IEnumerable<OpenedWaystone> waystones, IEnumerable<MapRun> runs)
    {
        MapRun[] inOrder = [.. runs.OrderBy(run => run.StartedAt)];
        var byId = inOrder.ToDictionary(run => run.Id);
        var picks = waystones.Where(waystone => waystone.PickedRun is not null).ToLookup(waystone => waystone.PickedRun!);
        OpenedWaystone[] unpicked = [.. waystones.Where(waystone => waystone.PickedRun is null).OrderBy(waystone => waystone.OpenedAt)];
        var picked = picks.SelectMany(group => group.OrderByDescending(waystone => waystone.PickedAt).Select((waystone, place) =>
            byId.GetValueOrDefault(group.Key) is not { } run ? Of(waystone, WaystoneFate.NoMap)
            : place == 0 ? Of(waystone, WaystoneFate.Matched, run) : Of(waystone, WaystoneFate.NotUsed)));
        return
        [
            .. picked,
            .. unpicked.Select((waystone, at) =>
            {
                var latest = waystone.OpenedAt + Window;
                var run = inOrder.FirstOrDefault(run => run.StartedAt > waystone.OpenedAt);
                var next = unpicked.ElementAtOrDefault(at + 1);
                if (next is not null && (run is null || next.OpenedAt < run.StartedAt))
                    return Of(waystone, next.OpenedAt <= latest ? WaystoneFate.NotUsed : WaystoneFate.NoMap);
                if (run is null)
                    return Of(waystone, WaystoneFate.Waiting);
                if (run.StartedAt > latest)
                    return Of(waystone, WaystoneFate.NoMap);
                return picks.Contains(run.Id) ? Of(waystone, WaystoneFate.NotUsed) : Of(waystone, WaystoneFate.Matched, run);
            })
        ];
    }

    static WaystoneUse Of(OpenedWaystone waystone, WaystoneFate fate, MapRun? run = null) => new(
        waystone.Id.Value, waystone.Name, waystone.Rarity, waystone.Tier, waystone.Unidentified, waystone.Modifiers, waystone.OpenedAt, waystone.OpenedAt + Window,
        fate, waystone.PickedRun is not null, run?.Id ?? string.Empty, run?.AreaName ?? string.Empty);
}
