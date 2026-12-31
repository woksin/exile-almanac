using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Hindsight;
using ExileAlmanac.Vault.Hindsight.Selling;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Specs.Vault.Hindsight.Selling.for_SaleHindsight;

public class when_looking_back_at_sales : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly PricePoint[] _history = [new(_now.AddDays(-20), 2), new(_now.AddDays(-14), 3), new(_now.AddDays(-1), 5)];
    SaleHindsight[] _sales = [];

    void Because() => _sales =
    [
        .. SaleHindsight.From(
            [Sold("Orb", "Currency", 10, 15), Sold("Orb", "Currency", 10, 3), Sold("Orb", "Currency", 10, 25), Sold("Orb", "Rare", 1, 9)],
            new([new("list", "League", "Currency", [new("orb", "Orb", 5, 1, _history, _history)])]), _now)
    ];

    [Fact] void should_value_the_stack_when_it_was_sold() => After(15).ThenDivine.ShouldEqual(20);
    [Fact] void should_value_it_a_week_later() => After(15).WeekLaterDivine.ShouldEqual(30);
    [Fact] void should_value_it_now() => After(15).NowDivine.ShouldEqual(50);
    [Fact] void should_not_guess_a_week_that_is_not_over() => After(3).WeekLaterDivine.ShouldBeNull();
    [Fact] void should_not_guess_a_price_from_before_the_history() => After(25).ThenDivine.ShouldBeNull();
    [Fact] void should_have_no_price_for_a_rare_item_with_the_same_name() => After(9).ItemId.ShouldBeNull();

    SaleHindsight After(int days) => _sales.Single(sale => sale.SoldAt == _now.AddDays(-days));

    static Sale Sold(string name, string rarity, int stack, int daysAgo) => new(
        Guid.NewGuid(), "League", new(string.Empty, rarity, name, string.Empty, 0, stack, []), SaleState.Sold, [new(_now.AddDays(-daysAgo), 1)], 1, _now.AddDays(-daysAgo));
}
