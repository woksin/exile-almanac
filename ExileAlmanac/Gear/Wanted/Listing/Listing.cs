using ExileAlmanac.Gear.Wanted.Changing;
using ExileAlmanac.Gear.Wanted.Finding;
using ExileAlmanac.Gear.Wanted.GivingUp;
using ExileAlmanac.Gear.Wanted.Wanting;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Wanted.Listing;

/// <summary>What the player is looking for, or how the search ended.</summary>
[ReadModel]
public record WantedItem(WishId Id, WishDetails Details, DateTimeOffset WantedAt, DateTimeOffset? ClosedAt, string FoundItem, double? PaidDivine)
{
    /// <summary>Whether the player is still looking.</summary>
    public bool IsOpen => ClosedAt is null;

    /// <summary>Whole days from making the wish to closing it, or zero when still open.</summary>
    public int DaysSearched => ClosedAt is { } closed ? Math.Max(0, (closed - WantedAt).Days) : 0;

    /// <summary>Wishes, open first, then newest first.</summary>
    public static ISubject<IEnumerable<WantedItem>> Wishes(IReadModels models, bool openOnly = false) =>
        models.Observe<WantedItem>().Select(wishes => (IEnumerable<WantedItem>)[.. wishes.Where(wish => !openOnly || wish.IsOpen)
            .OrderByDescending(wish => wish.IsOpen).ThenByDescending(wish => wish.ClosedAt ?? wish.WantedAt).ThenBy(wish => wish.Id.Value)]).AsLiveQuery();

    public static WantedItem Reduce(ItemWanted wanted, WantedItem? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), wanted.Details, wanted.WantedAt, null, string.Empty, null);

    public static WantedItem? Reduce(WantedItemChanged changed, WantedItem? current) =>
        current is null ? null : current with { Details = changed.Details };

    public static WantedItem? Reduce(WantedItemFound found, WantedItem? current) =>
        current is null ? null : current with { ClosedAt = found.FoundAt, FoundItem = ItemText.Parse(found.Text)?.Name ?? string.Empty, PaidDivine = found.PaidDivine };

    public static WantedItem? Reduce(SearchGivenUp givenUp, WantedItem? current) =>
        current is null ? null : current with { ClosedAt = givenUp.GaveUpAt };
}
