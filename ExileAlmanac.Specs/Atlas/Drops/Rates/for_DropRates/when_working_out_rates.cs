using ExileAlmanac.Atlas.Drops;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Drops.Rates;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Specs.Atlas.Drops.for_DropBook;

namespace ExileAlmanac.Specs.Atlas.Drops.Rates.for_DropRates;

public class when_working_out_rates : Specification
{
    DropRates _rates = null!;

    void Because() => _rates = After(20);

    [Fact] void should_count_maps_and_not_items() => (_rates.Items[0].Name, _rates.Items[0].Found, _rates.Items[0].MapsWith, _rates.Items[0].Per100).ShouldEqual(("Orb", 6, 2, 10d));
    [Fact] void should_leave_out_drops_from_maps_that_were_not_logged() => _rates.Items.Length.ShouldEqual(1);
    [Fact] void should_have_enough_at_twenty_maps() => (_rates.Maps, _rates.Enough).ShouldEqual((20, true));
    [Fact] void should_not_have_enough_one_map_before() => (After(19).Maps, After(19).Enough).ShouldEqual((19, false));

    static DropRates After(int maps)
    {
        Drop[] drops = [TestMaps.Found(2, "Orb", 3), TestMaps.Found(2, "orb"), TestMaps.Found(3, "Orb", 2), TestMaps.Found(1, "Other orb")];
        return DropRates.Build(DropBook.Build(
            [.. Enumerable.Range(1, maps + 1).Select(map => TestMaps.Visit(map)), TestMaps.Visit(maps + 2, AreaKind.Town)],
            [], [TestMaps.Log(1.5)], [], drops, [])).Single(rates => rates.Scope == DropScope.Everything);
    }
}
