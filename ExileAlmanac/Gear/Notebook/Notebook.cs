using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Gear.Notebook;

/// <summary>Where an item is now, as far as the notebook knows.</summary>
public enum ItemPlace
{
    Unknown = 0,
    Kept = 1,
    Worn = 2,
    Offered = 3,
    Sold = 4
}

/// <summary>Something that happened to an item.</summary>
public enum ItemMomentKind
{
    Unknown = 0,
    Kept = 1,
    PutOn = 2,
    Replaced = 3,
    TakenOff = 4,
    Offered = 5,
    Sold = 6,
    Withdrawn = 7,
    BaseOfCraft = 8,
    CraftFinished = 9
}

/// <summary>A moment in an item's life.</summary>
/// <param name="At">When.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Character">Who wore it, or empty.</param>
/// <param name="Slot">Where it was worn, or unknown.</param>
/// <param name="Other">What it replaced or was replaced by, or what the craft was for.</param>
/// <param name="Divine">The price or the cost of the craft, in Divine Orbs, or 0.</param>
public record ItemMoment(DateTimeOffset At, ItemMomentKind Kind, string Character, GearSlot Slot, string Other, double Divine);

/// <summary>A wish this notebook item meets.</summary>
public record MatchedWish(Guid Id, string Name);

/// <summary>An item in the notebook, with its lines read and everything known about its life.</summary>
/// <param name="Id">The entry.</param>
/// <param name="Text">The item as it was copied.</param>
/// <param name="Item">The item.</param>
/// <param name="Lines">Its lines.</param>
/// <param name="Origin">How the player came by it.</param>
/// <param name="PaidDivine">What was paid, or 0.</param>
/// <param name="Craft">The crafting project it came out of, or empty.</param>
/// <param name="Note">The latest note.</param>
/// <param name="KeptAt">When it was kept.</param>
/// <param name="Place">Where it is now.</param>
/// <param name="Slots">The slots it fits; none for a class without a known slot.</param>
/// <param name="Life">What happened to it, oldest first.</param>
[ReadModel]
public record KeptItem(
    NotebookItemId Id, string Text, ItemText Item, ItemLine[] Lines, ItemOrigin Origin, double PaidDivine, string Craft, string Note, DateTimeOffset KeptAt,
    ItemPlace Place, GearSlot[] Slots, ItemMoment[] Life)
{
    /// <summary>Weapon damage and defences from the copied properties.</summary>
    public ItemNumbers? Numbers => ItemNumbers.Of(Item);

    /// <summary>Open wishes this item meets.</summary>
    public MatchedWish[] MatchesWishes { get; init; } = [];

    /// <summary>The items that match, the latest kept first.</summary>
    /// <param name="models">The read models.</param>
    /// <param name="search">Words that all have to be somewhere in the item or its note, or empty.</param>
    /// <param name="mod">Part of a modifier, or empty.</param>
    /// <param name="atLeast">The least the modifier has to give; 0 for any.</param>
    /// <returns>The items, again after every change.</returns>
    public static ISubject<IEnumerable<KeptItem>> ItemsInNotebook(IReadModels models, string search = "", string mod = "", double atLeast = 0) =>
        Observe(models).CombineLatest(models.Observe<WantedItem>(), (items, wishes) => WithWishes(items.Where(item => item.Matches(search, mod, atLeast)), wishes))
            .AsLiveQuery();

    internal static IObservable<KeptItem[]> Observe(IReadModels models) =>
        models.Observe<NotebookItem>().CombineLatest(models.Observe<Sale>(), models.Observe<Craft>(), Build);

    static IEnumerable<KeptItem> WithWishes(IEnumerable<KeptItem> items, IEnumerable<WantedItem> wishes)
    {
        var open = wishes.Where(wish => wish.IsOpen).ToLookup(wish => wish.Details.ItemClass, StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var fitting = open[item.Item.Class];
            if (!fitting.Any())
            {
                yield return item;
                continue;
            }

            var lines = WishMatch.LinesOf(item.Item);
            var damage = item.Numbers?.Damage;
            yield return item with
            {
                MatchesWishes = [.. fitting.Where(wish => WishMatch.Of(wish, item.Item, lines, damage).Meets)
                    .OrderBy(wish => wish.Details.Name, StringComparer.OrdinalIgnoreCase).Select(wish => new MatchedWish(wish.Id.Value, wish.Details.Name))]
            };
        }
    }

    internal static KeptItem[] Build(IEnumerable<NotebookItem> items, IEnumerable<Sale> sales, IEnumerable<Craft> crafts)
    {
        NotebookItem[] kept = [.. items.Where(item => !item.Discarded)];
        var changes = Wardrobe.Changes(kept);
        var salesByItem = sales.Select(sale => (Known: ItemReading.Fingerprint(sale.Item), Sale: sale)).Where(entry => entry.Known is not null).ToLookup(entry => entry.Known, entry => entry.Sale);
        Craft[] projects = [.. crafts];
        return [.. kept.OrderByDescending(item => item.KeptAt).Select(item =>
        {
            // The same text is all there is to go by: the game does not give an item an identity of its own.
            var known = ItemReading.Fingerprint(item.Item);
            Sale[] own = known is null ? [] : [.. salesByItem[known]];
            var made = projects.Where(craft => craft.Id.Value.ToString() == item.Craft && craft.FinishedAt is not null)
                .Select(craft => new ItemMoment(craft.FinishedAt!.Value, ItemMomentKind.CraftFinished, string.Empty, GearSlot.Unknown, craft.Goal, craft.SpentDivine));
            var used = projects.Where(craft => known is not null && craft.Base is not null && ItemReading.Fingerprint(craft.Base) == known)
                .Select(craft => new ItemMoment(craft.StartedAt, ItemMomentKind.BaseOfCraft, string.Empty, GearSlot.Unknown, craft.Goal, 0));
            ItemMoment[] life =
            [
                .. new[] { new ItemMoment(item.KeptAt, ItemMomentKind.Kept, string.Empty, GearSlot.Unknown, string.Empty, item.PaidDivine) }
                    .Concat(made).Concat(used).Concat(own.SelectMany(Moments)).Concat(Moments(item, changes)).OrderBy(moment => moment.At)
            ];
            return new KeptItem(
                item.Id, item.Text, item.Item, ItemReading.Read(item.Text), item.Origin, item.PaidDivine, item.Craft, item.Note, item.KeptAt, PlaceOf(life),
                GearSlots.For(item.Item), life);
        })];
    }

    internal bool Matches(string? search, string? mod, double atLeast)
    {
        var words = (search ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.All(word => Text.Contains(word, StringComparison.OrdinalIgnoreCase) || Note.Contains(word, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(mod) || HasMod(mod.Trim(), atLeast));
    }

    // The base and a suffix can both give the same modifier, so what counts is what they give together.
    bool HasMod(string mod, double atLeast) =>
        Lines.Where(line => line.Text.Contains(mod, StringComparison.OrdinalIgnoreCase) || line.Stat.Contains(mod, StringComparison.OrdinalIgnoreCase))
            .GroupBy(line => line.Stat).Any(lines => atLeast == 0 || (lines.First().Numbers.Length > 0 && lines.Sum(line => line.Numbers[0]) >= atLeast));

    static ItemPlace PlaceOf(ItemMoment[] life)
    {
        var worn = life.LastOrDefault(moment => moment.Kind is ItemMomentKind.PutOn or ItemMomentKind.Replaced or ItemMomentKind.TakenOff);
        var sale = life.LastOrDefault(moment => moment.Kind is ItemMomentKind.Offered or ItemMomentKind.Sold or ItemMomentKind.Withdrawn);
        var isWorn = worn?.Kind == ItemMomentKind.PutOn;
        return sale?.Kind switch
        {
            ItemMomentKind.Offered => ItemPlace.Offered,
            ItemMomentKind.Sold when !isWorn || worn!.At < sale.At => ItemPlace.Sold,
            _ => isWorn ? ItemPlace.Worn : ItemPlace.Kept
        };
    }

    static IEnumerable<ItemMoment> Moments(Sale sale)
    {
        yield return new(sale.Asked[0].At, ItemMomentKind.Offered, string.Empty, GearSlot.Unknown, string.Empty, sale.Asked[0].Divine);
        if (sale is { ClosedAt: { } closed, State: SaleState.Sold })
            yield return new(closed, ItemMomentKind.Sold, string.Empty, GearSlot.Unknown, string.Empty, sale.SoldDivine);
        else if (sale.ClosedAt is { } withdrawn)
            yield return new(withdrawn, ItemMomentKind.Withdrawn, string.Empty, GearSlot.Unknown, string.Empty, 0);
    }

    static IEnumerable<ItemMoment> Moments(NotebookItem item, GearChange[] changes)
    {
        foreach (var change in changes)
        {
            if (change.Item?.Id == item.Id)
                yield return new(change.At, ItemMomentKind.PutOn, change.Character, change.Slot, change.Before?.Item.Name ?? string.Empty, 0);
            else if (change.Before?.Id == item.Id && change.Item is not null)
                yield return new(change.At, ItemMomentKind.Replaced, change.Character, change.Slot, change.Item.Item.Name, 0);
            else if (change.Before?.Id == item.Id && !changes.Any(other => other.At == change.At && other.Item?.Id == item.Id))
                yield return new(change.At, ItemMomentKind.TakenOff, change.Character, change.Slot, string.Empty, 0);
        }
    }
}
