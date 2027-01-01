using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Builds.Follow.Equipment;

/// <summary>What is worn or kept that fits one slot in the guide.</summary>
public record GuideSlot(string Slot, ItemText Item, string Worn, bool WornSlotKnown, int LinesMet, WaystoneLine[] Lines,
    bool WornUnique, bool KeptUnique, string WishName, bool OpenWish);

/// <summary>One alternate item set compared to Gear, or the jewels from one tree.</summary>
public record ComparedSet(GuideSlot[] Slots);

/// <summary>All gear comparisons for one character, in the same order as the guide's sets and trees.</summary>
[ReadModel]
public record GuideEquipment(Guid Revision, ComparedSet[] Sets, ComparedSet[] Jewels)
{
    /// <summary>Holds the guide's equipment up to what the player has put on and kept.</summary>
    public static ISubject<IEnumerable<GuideEquipment>> GearForGuide(string character, IReadModels models) =>
        models.Observe<FollowedBuild>().CombineLatest(models.Observe<NotebookItem>(), models.Observe<Sale>(), models.Observe<WantedItem>(),
            (guides, items, sales, wishes) => guides.FirstOrDefault(guide => guide.Id.Value == character) is { } guide
                ? (IEnumerable<GuideEquipment>)[Compare(guide, items, sales, wishes)] : []).AsLiveQuery();

    static GuideEquipment Compare(FollowedBuild guide, IEnumerable<NotebookItem> items, IEnumerable<Sale> sales, IEnumerable<WantedItem> wishes)
    {
        var kept = items.Where(item => !item.Discarded).ToArray();
        var worn = Wardrobe.WornAt(Wardrobe.Changes(kept), guide.Id.Value, DateTimeOffset.MaxValue).ToDictionary(change => change.Slot, change => change.Item!.Item);
        var sold = sales.Where(sale => sale.State == SaleState.Sold).Select(sale => ItemReading.Fingerprint(sale.Item)).OfType<string>().ToHashSet();
        var uniques = kept.Where(item => item.Item.Rarity == "Unique" && !(ItemReading.Fingerprint(item.Item) is { } print && sold.Contains(print)))
            .Select(item => item.Item.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var classes = kept.Select(entry => entry.Item).Where(item => item.Class.Length > 0).ToLookup(BaseName, StringComparer.OrdinalIgnoreCase);
        var open = wishes.Where(wish => wish.IsOpen && wish.Details.Character == guide.Id.Value).Select(wish => wish.Details.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        ComparedSet Set(WornItem[] entries) => new([.. entries.Select(entry => Slot(entry, worn, uniques, classes, guide.Name, open))]);
        return new(guide.Revision, [.. guide.Guide.ItemSets.Select(set => Set(set.Items))], [.. guide.Guide.Stages.Select(stage => Set(stage.Jewels))]);
    }

    static GuideSlot Slot(WornItem entry, Dictionary<GearSlot, ItemText> wardrobe, HashSet<string> uniques, ILookup<string, ItemText> classes, string guide, HashSet<string> wishes)
    {
        var slot = SaidSlot(entry.Slot);
        var worn = wardrobe.GetValueOrDefault(slot);
        var item = entry.Item;
        if (item.Class.Length == 0)
            item = item with { Class = ItemClass(slot, classes[BaseName(item)]) };
        var lines = WishMatch.ModifierLinesOf(item);
        var wish = $"{entry.Slot}: {guide}";
        if (wish.Length > 80)
            wish = wish[..80];
        return new(entry.Slot, item, worn?.Name ?? string.Empty, slot != GearSlot.Unknown,
            item.Rarity == "Rare" && worn is not null ? LinesMet(lines, worn) : 0, lines,
            item.Rarity == "Unique" && worn?.Rarity == "Unique" && string.Equals(worn.Name, item.Name, StringComparison.OrdinalIgnoreCase),
            item.Rarity == "Unique" && uniques.Contains(item.Name), wish, wishes.Contains(wish));
    }

    internal static int LinesMet(WaystoneLine[] guide, ItemText worn)
    {
        var actual = WishMatch.ModifierLinesOf(worn);
        return guide.Count(line => WishMatch.Against(new(line.Pattern, line.Value, false), actual, exact: true).Met);
    }

    static string BaseName(ItemText item) => item.Base.Length == 0 ? item.Name : item.Base;

    static string ItemClass(GearSlot slot, IEnumerable<ItemText> sameBase)
    {
        var classes = sameBase.Select(item => item.Class).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
        if (classes.Length == 1)
            return classes[0];
        return slot switch
        {
            GearSlot.Helmet => "Helmets", GearSlot.BodyArmour => "Body Armours", GearSlot.Gloves => "Gloves", GearSlot.Boots => "Boots",
            GearSlot.Belt => "Belts", GearSlot.Amulet => "Amulets", GearSlot.LeftRing or GearSlot.RightRing => "Rings", _ => string.Empty
        };
    }

    // The Gear notebook has neither alternate weapon slots nor jewel sockets. Do not substitute the main set for those.
    static GearSlot SaidSlot(string slot) => slot switch
    {
        "Weapon 1" => GearSlot.MainHand, "Weapon 2" => GearSlot.OffHand, "Helmet" => GearSlot.Helmet, "Body Armour" => GearSlot.BodyArmour,
        "Gloves" => GearSlot.Gloves, "Boots" => GearSlot.Boots, "Belt" => GearSlot.Belt, "Amulet" => GearSlot.Amulet,
        "Ring 1" => GearSlot.LeftRing, "Ring 2" => GearSlot.RightRing, _ => GearSlot.Unknown
    };
}
