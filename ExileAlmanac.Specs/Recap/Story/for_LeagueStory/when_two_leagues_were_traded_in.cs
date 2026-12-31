using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Recap.Story;
using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Story.for_LeagueStory;

public class when_two_leagues_were_traded_in : Specification
{
    LeagueStory _chosen = null!;
    LeagueStory _latest = null!;

    void Because()
    {
        _chosen = Tell("Old");
        _latest = Tell(LeagueStory.Latest);
    }

    [Fact] void should_only_tell_of_the_chosen_league() => (_chosen.Id, _chosen.Sale, _chosen.Richest).ShouldEqual(("Old", null, null));
    [Fact] void should_take_the_league_used_last_when_none_is_chosen() => _latest.Id.ShouldEqual("New");
    [Fact] void should_find_the_richest_count() => (_latest.Richest!.Divine, _latest.Richest.TopItem, _latest.Richest.Counts).ShouldEqual((12, "Orb", 2));
    [Fact] void should_find_the_best_sale() => (_latest.Sale!.Divine, _latest.Sale.AskedDivine, _latest.Sale.AllDivine).ShouldEqual((8, 10, 11));
    [Fact] void should_find_the_dearest_craft_and_what_it_took() => (_latest.Craft!.SpentDivine, _latest.Craft.TopItem, _latest.Craft.TopDivine).ShouldEqual((7, "Orb", 6));
    [Fact] void should_quote_a_divine_orb_in_exalted_orbs() => _latest.Divine!.Prices.ShouldEqual([100, 200, 400]);

    static LeagueStory Tell(string league) => LeagueStory.Build(
        league, DateTimeOffset.UnixEpoch, [Stay(Map, Noon(1), 60)],
        [new VaultLedger("New", [new(Noon(3), [Held(6)]), new(Noon(4), [Held(1)])]), new VaultLedger("Old", [new(Noon(2), [Held(9)])])],
        [Sold("New", 10, 8), Sold("New", 3, 3), Sold("Old", 50, 50)],
        [new Craft(Guid.NewGuid(), "New", "A ring", null, 1, CraftState.Underway, [new(Noon(3), "orb", "Orb", 3, 2, string.Empty)], 7, 0, string.Empty, Noon(3), null)],
        [new PriceList("New/Currency", "New", "Currency", [new(Goods.Exalted, "Exalted Orb", 0.0025, 9, [], [new(Noon(1), 0.01), new(Noon(2), 0.005), new(Noon(3), 0.0025)])])]).Single();

    static CountedItem Held(int count) => new("orb", "Orb", count, 2);

    static Sale Sold(string league, double asked, double sold) => new(
        Guid.NewGuid(), league, new ItemText("Rings", "Rare", "Doom Loop", "Gold Ring", 80, 1, []), SaleState.Sold, [new(Noon(2), asked)], sold, Noon(league == "New" ? 3 : 2));
}
