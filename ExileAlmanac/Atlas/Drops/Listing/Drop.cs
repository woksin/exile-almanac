using ExileAlmanac.Atlas.Drops.Correcting;
using ExileAlmanac.Atlas.Drops.Counting;
using ExileAlmanac.Atlas.Drops.Finding;
using ExileAlmanac.Atlas.Drops.LeavingOut;
using ExileAlmanac.Atlas.Drops.Moving;
using ExileAlmanac.Atlas.Drops.Starting;
using ExileAlmanac.Atlas.Drops.Stopping;
using ExileAlmanac.Atlas.Runs;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Drops.Listing;

/// <summary>Something that dropped.</summary>
/// <param name="Id">The drop.</param>
/// <param name="League">The league.</param>
/// <param name="Item">What it was.</param>
/// <param name="RunId">The map it dropped in.</param>
/// <param name="FoundAt">When it was logged.</param>
[ReadModel]
public record Drop(DropId Id, string League, ItemText Item, string RunId, DateTimeOffset FoundAt)
{
    public static Drop Reduce(DropFound found, Drop? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), found.League, found.Item, found.RunId, found.FoundAt);

    public static Drop? Reduce(DropMoved moved, Drop? current) => current is null ? null : current with { RunId = moved.RunId };

    public static Drop? Reduce(DropLoggedByMistake mistake, Drop? current) => null;
}

/// <summary>A time during which the player logged every drop.</summary>
/// <param name="What">What the player meant to log.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="StoppedAt">When it stopped, or null while it goes on.</param>
public record LoggingStretch(string What, DateTimeOffset StartedAt, DateTimeOffset? StoppedAt);

/// <summary>When the player logged drops.</summary>
/// <param name="Id">Always this machine.</param>
/// <param name="On">Whether the player is logging now.</param>
/// <param name="Stretches">Every stretch, oldest first.</param>
[ReadModel]
public record DropLog(string Id, bool On, LoggingStretch[] Stretches)
{
    /// <summary>When drops were logged; empty until logging started once.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<DropLog>> CurrentDropLog(IReadModels models) => models.Observe<DropLog>().AsLiveQuery();

    public static DropLog Reduce(DropLoggingStarted started, DropLog? current, EventContext context) =>
        new(context.EventSourceId.Value, true, [.. current?.Stretches ?? [], new(started.What, started.StartedAt, null)]);

    public static DropLog? Reduce(DropLoggingStopped stopped, DropLog? current) => current is null ? null : current with
    {
        On = false, Stretches = [.. current.Stretches[..^1], current.Stretches[^1] with { StoppedAt = stopped.StoppedAt }]
    };
}

/// <summary>What the player said about the drops of one map.</summary>
/// <param name="Id">The map.</param>
/// <param name="LeftOut">Whether it is kept out of the rates.</param>
[ReadModel]
public record DropMark(MapRunId Id, bool LeftOut)
{
    public static DropMark Reduce(RunDropsMissed missed, DropMark? current, EventContext context) => new(context.EventSourceId.Value, true);

    public static DropMark Reduce(RunDropsCounted counted, DropMark? current, EventContext context) => new(context.EventSourceId.Value, false);
}
