using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Hindsight;
using ExileAlmanac.Vault.Hindsight.Holding;

namespace ExileAlmanac.Specs.Vault.Hindsight.Holding.for_HoldingHindsight;

public class when_prices_moved_after_two_counts : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    HoldingHindsight[] _counts = [];

    // Ten orbs went from 2 to 3 to 1, while four gems went from 1 to 1.5 and were sold.
    void Because() => _counts =
    [
        .. HoldingHindsight.From(
            [
                new(_at, [new("orb", "Orb", 10, 2), new("gem", "Gem", 4, 1)]),
                new(_at.AddDays(1), [new("orb", "Orb", 20, 3), new("gem", "Gem", 0, 1.5)])
            ],
            new([new("list", "League", "Currency", [new("orb", "Orb", 1, 1, [], []), new("gem", "Gem", 2, 1, [], [])])]))
    ];

    [Fact] void should_put_the_latest_first() => _counts[0].Until.ShouldBeNull();
    [Fact] void should_follow_the_last_count_until_now() => (_counts[0].Divine, _counts[0].LaterDivine).ShouldEqual((60, 20));
    [Fact] void should_follow_an_earlier_count_until_the_next() => (_counts[1].Divine, _counts[1].LaterDivine).ShouldEqual((24, 36));
    [Fact] void should_not_mix_in_items_that_came_later() => _counts[1].NowDivine.ShouldEqual(18);
    [Fact] void should_name_the_item_that_did_the_most() => (_counts[1].MostFrom, _counts[1].MostDivine).ShouldEqual(("Orb", 10));
}
