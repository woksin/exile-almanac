using ExileAlmanac.Keeping.Restoring;
using ExileAlmanac.Market.Watches.Dropping;
using ExileAlmanac.Market.Watches.Reaching;
using ExileAlmanac.Market.Watches.Setting;

namespace ExileAlmanac.Market.Watches.Listing;

/// <summary>A price the player waits for.</summary>
/// <param name="Id">The watch.</param>
/// <param name="League">The league.</param>
/// <param name="ItemId">The item.</param>
/// <param name="ItemName">Its name.</param>
/// <param name="Direction">Which way the price has to go.</param>
/// <param name="Divine">The price waited for.</param>
/// <param name="SetAt">When the watch was set.</param>
/// <param name="ReachedDivine">The price that reached it, or 0.</param>
/// <param name="ReachedAt">When it was reached.</param>
/// <param name="Dropped">Whether the player stopped waiting.</param>
[ReadModel]
public record PriceWatch(
    PriceWatchId Id, string League, string ItemId, string ItemName, PriceDirection Direction, double Divine,
    DateTimeOffset SetAt, double ReachedDivine, DateTimeOffset? ReachedAt, bool Dropped)
{
    /// <summary>When a restored watch can start reacting to newly collected prices.</summary>
    public DateTimeOffset? RestoredAt { get; init; }

    /// <summary>Whether the reached price came from an export rather than a new observation.</summary>
    public bool ReachedInRestore { get; init; }

    /// <summary>The watches that have not been dropped, reached ones first, then newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The watches, again after every change.</returns>
    public static ISubject<IEnumerable<PriceWatch>> PriceWatches(IReadModels models) =>
        models.Observe<PriceWatch>().Select(watches => (IEnumerable<PriceWatch>)[.. watches.Where(watch => !watch.Dropped)
            .OrderByDescending(watch => watch.ReachedAt).ThenByDescending(watch => watch.SetAt)]).AsLiveQuery();

    public static PriceWatch Reduce(PriceWatchSet set, PriceWatch? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), set.League, set.ItemId, set.ItemName, set.Direction, set.Divine, context.Occurred, 0, null, false) { RestoredAt = RestoredHistory.When(context) };

    public static PriceWatch? Reduce(PriceTargetReached reached, PriceWatch? current, EventContext context) =>
        current is null ? null : current with { ReachedDivine = reached.Divine, ReachedAt = reached.ReachedAt, ReachedInRestore = RestoredHistory.Contains(context) };

    public static PriceWatch? Reduce(PriceWatchDropped dropped, PriceWatch? current) =>
        current is null ? null : current with { Dropped = true };

    internal bool WatchesPricesAt(DateTimeOffset at) => at >= (RestoredAt ?? SetAt);

    internal bool IsReachedBy(double price) => Direction == PriceDirection.AtMost ? price <= Divine : price >= Divine;
}
