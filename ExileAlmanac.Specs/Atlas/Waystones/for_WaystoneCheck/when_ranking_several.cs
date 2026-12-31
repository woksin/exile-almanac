using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Checking;
using ExileAlmanac.Atlas.Waystones.Listing;

namespace ExileAlmanac.Specs.Atlas.Waystones.for_WaystoneCheck;

public class when_ranking_several : Specification
{
    static readonly WaystoneRule[] _rules =
    [
        Rule(WaystoneWish.Avoid, "Ground", "burned too often"), Rule(WaystoneWish.LookFor, "Pack Size", string.Empty), Rule(WaystoneWish.LookFor, "Rare Monsters", string.Empty)
    ];

    WaystoneCheck _check = null!;

    // The second starts on the last line of the first, as it does when one is pasted right after another.
    void Because() => _check = WaystoneCheck.Of(
        Stone("Hidden", "Unidentified") + Stone("Burning", "Area has patches of Ignited Ground\n9% increased Pack Size\n9% more Rare Monsters")
        + Stone("Plain", "25% more Monster Life") + Stone("Rich", "9% increased Pack Size\nMore Pack Size\n9% more Rare Monsters") + Stone("Other", "5% more Monster Life")
        + "Item Class: Rings\nRarity: Rare\nDoom Whorl\nSapphire Ring",
        _rules);

    static WaystoneRule Rule(WaystoneWish wish, string text, string reason) => new(Guid.NewGuid(), wish, text, null, null, reason, DateTimeOffset.UnixEpoch);

    static string Stone(string name, string lines) => $"Item Class: Waystones\nRarity: Rare\n{name}\nWaystone (Tier 15)\n--------\n{lines}";

    [Fact] void should_order_by_rules_to_avoid_then_rules_to_look_for() => _check.Stones.Select(stone => stone.Name).ShouldEqual(["Rich", "Plain", "Other", "Burning", "Hidden"]);
    [Fact] void should_let_equals_share_a_place() => _check.Stones.Select(stone => stone.Rank).ShouldEqual([1, 2, 2, 4, 5]);
    [Fact] void should_count_a_rule_once_when_it_fits_two_lines() => _check.Stones[0].ToLookFor.ShouldEqual(2);
    [Fact] void should_give_the_reason_on_the_line_it_is_about() => _check.Stones[3].Modifiers[0].Hits.Single().Reason.ShouldEqual("burned too often");
    [Fact] void should_leave_out_other_items() => _check.OtherItems.ShouldEqual(1);
}
