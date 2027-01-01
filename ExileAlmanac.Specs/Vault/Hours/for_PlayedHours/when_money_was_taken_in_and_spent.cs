using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Vault.Hours.Reading;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class when_money_was_taken_in_and_spent : almanac_with_counts
{
    void Establish()
    {
        CountIn(League, Count(0, 10), Count(2, 15), Count(4, 15));
        SaleAt(2, SaleState.Sold, 10);
        SaleAt(1, SaleState.Withdrawn, 40);
        var craft = Guid.NewGuid();
        Given(craft.ToString(), new Craft(craft, League, "Wand", null, 7, CraftState.Finished,
            [new(_at.AddHours(1), "orb", "Orb", 2, 1.5, ""), new(_at.AddHours(3), "orb", "Orb", 1, 2, "")], 12, 6, "", _at, _at.AddHours(3)));
        var wish = Guid.NewGuid();
        Given(wish.ToString(), new WantedItem(wish, new("Boots", "Boots", "", [], null, ""), _at, _at.AddHours(1), "Boots", 1));
    }

    Task Because() => ReadHours();

    CountStretch[] Stretches => _reports.Single().Stretches;

    [Fact] void should_explain_item_change_without_adding_a_sale_to_it() => Parts(Stretches[^1]).ShouldEqual((5d, 10d, 3d, 1d, -1d));

    [Fact] void should_count_a_sale_at_the_close_in_only_one_stretch_and_charge_steps_when_spent() => Parts(Stretches[0]).ShouldEqual((0d, 0d, 2d, 0d, 2d));

    static (double, double, double, double?, double) Parts(CountStretch stretch) =>
        (stretch.FromItems, stretch.SoldDivine, stretch.CraftDivine, stretch.BoughtDivine, stretch.EverythingElse);

    void SaleAt(int hour, SaleState state, double divine)
    {
        var id = Guid.NewGuid();
        Given(id.ToString(), new Sale(id, League, null!, state, [], divine, _at.AddHours(hour)));
    }
}
