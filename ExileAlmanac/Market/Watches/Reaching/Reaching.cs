using Cratis.Arc.Commands;
using Cratis.Chronicle.Reactors;
using ExileAlmanac.Keeping.Restoring;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Market.Watches.Listing;
using ExileAlmanac.Market.Watches.Setting;

namespace ExileAlmanac.Market.Watches.Reaching;

/// <summary>Records that a watched price was reached. A watch is reached once.</summary>
/// <param name="WatchId">The watch.</param>
/// <param name="Divine">The price seen.</param>
/// <param name="ReachedAt">When it was seen.</param>
[Command]
[ProtocolOnly]
public record RecordPriceReached(PriceWatchId WatchId, double Divine, DateTimeOffset ReachedAt)
{
    public IEnumerable<object> Handle(PriceWatch? watch) =>
        watch is { Dropped: false, ReachedAt: null } && watch.IsReachedBy(Divine) ? [new PriceTargetReached(Divine, ReachedAt)] : [];
}

[EventType("price-target-reached")]
public record PriceTargetReached(double Divine, DateTimeOffset ReachedAt);

/// <summary>
/// Compares every recorded move with the prices the player waits for. Old moves are never compared again: moves from
/// before a watch was set are skipped, and a watch is reached only once.
/// </summary>
[OnceOnly]
public class PriceWatcher(IReadModels models, ICommandPipeline pipeline) : IReactor
{
    /// <summary>A price that is already good enough when the watch is set counts at once, rather than at its next move.</summary>
    public async Task Set(PriceWatchSet set, EventContext context)
    {
        if (RestoredHistory.Contains(context))
            return;

        var lists = await models.GetInstances<PriceList>();
        var item = lists.Where(list => list.League == set.League).SelectMany(list => list.Items).FirstOrDefault(priced => priced.ItemId == set.ItemId);
        if (item is not null)
            await pipeline.Execute(new RecordPriceReached(Guid.Parse(context.EventSourceId.Value), item.Divine, context.Occurred));
    }

    public async Task Moved(PricesMoved moved)
    {
        var prices = moved.Prices.ToDictionary(price => price.ItemId, price => price.Divine);
        foreach (var watch in await models.GetInstances<PriceWatch>())
        {
            if (watch is { Dropped: false, ReachedAt: null } && watch.WatchesPricesAt(moved.MovedAt) && watch.League == moved.League && prices.TryGetValue(watch.ItemId, out var divine) && watch.IsReachedBy(divine))
                await pipeline.Execute(new RecordPriceReached(watch.Id, divine, moved.MovedAt));
        }
    }
}
