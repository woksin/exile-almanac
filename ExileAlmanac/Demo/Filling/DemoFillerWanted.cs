using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Finding;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Gear.Wanted.Wanting;

namespace ExileAlmanac.Demo.Filling;

public sealed partial class DemoFiller
{
    internal static readonly WishId WantedRing = Id("wanted ring");
    internal static readonly WishId WantedHelmet = Id("wanted helmet");
    internal static readonly WishId WantedSpear = Id("wanted spear");
    internal static readonly WishId WantedBoots = Id("wanted boots");

    async Task WriteDownWishes(CancellationToken cancellationToken)
    {
        var wishes = (await All<WantedItem>()).ToDictionary(wish => wish.Id);
        (WishId Id, WishDetails Details)[] examples =
        [
            (WantedRing, new("Cold and chaos on one ring", "Rings", InventedLog.Second,
                [new("to Cold Resistance", 35, true), new("to Chaos Resistance", 20, true), new("to maximum Life", 65, false)], 3, "So the other ring can stay.")),
            (WantedHelmet, new("More shield on the helmet", "Helmets", InventedLog.Second,
                [new("to maximum Energy Shield", 110, true), new("to Lightning Resistance", 25, false)], null, "Keep a little more shield for bosses.")),
            (WantedSpear, new("An elemental spear", "Spears", InventedLog.Second,
                [new("increased Attack Speed", 10, false)], 6, "Frost Point is close, but not enough to buy for.", new(DamageKind.Elemental, 80))),
            (WantedBoots, new("Faster boots", "Boots", InventedLog.Second,
                [new("increased Movement Speed", 30, true), new("to Lightning Resistance", 30, false)], 2, "For the long maps."))
        ];
        foreach (var (id, details) in examples.Where(example => !wishes.ContainsKey(example.Id)))
            await Tell(new WantItem(id, details), cancellationToken);

        if (wishes.GetValueOrDefault(WantedBoots) is null or { IsOpen: true })
        {
            await Until<WantedItem>(all => all.Any(wish => wish.Id == WantedBoots), cancellationToken);
            var boots = InventedItems.Gear.Single(item => item.Slot == Gear.GearSlot.Boots);
            await Tell(new FindWantedItem(WantedBoots, boots.Text, 0), cancellationToken);
        }
    }
}
