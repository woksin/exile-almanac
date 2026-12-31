using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Savings.Listing;
using ExileAlmanac.Vault.Savings.Measuring;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Vault.Savings.Measuring.for_SavingProgress;

public class when_earnings_and_prices_both_moved : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    SavingProgress _everything = null!;
    SavingProgress _orbsOnly = null!;
    SavingProgress _uncounted = null!;

    // Two staffs cost 40 at the start and 60 now. Ten orbs at 1 became fourteen, and an orb is worth 1.5 now. The gem was found after the start.
    void Because()
    {
        var ledger = new VaultLedger("League",
        [
            new(_at, [new("orb", "Orb", 10, 1)]),
            new(_at.AddDays(2), [new("orb", "Orb", 14, 1), new("gem", "Gem", 1, 5)])
        ]);
        PriceList[] prices = [new("League|Currency", "League", "Currency", [Priced("orb", 1.5), Priced("gem", 5), Priced("staff", 30)])];
        var saving = new Saving(Guid.NewGuid(), "League", "staff", "Staff", 2, 20, [], 10, SavingState.Underway, _at.AddDays(1), null, null);
        _everything = SavingProgress.Measure(saving, ledger, prices, []);
        _orbsOnly = SavingProgress.Measure(saving with { Only = [new("orb", "Orb")] }, ledger, prices, []);
        _uncounted = SavingProgress.Measure(saving with { SavedDivine = null }, null, prices, []);
    }

    [Fact] void should_follow_the_price_of_the_target() => _everything.TargetMoved.ShouldEqual(20);
    [Fact] void should_know_what_was_left_at_the_start() => _everything.Saved!.LeftAtStart.ShouldEqual(30);
    [Fact] void should_count_new_items_as_earned() => _everything.Saved!.Earned.ShouldEqual(9);
    [Fact] void should_keep_price_moves_apart() => _everything.Saved!.FromPrices.ShouldEqual(7);
    [Fact] void should_have_the_rest_left() => _everything.Saved!.Left.ShouldEqual(34);
    [Fact] void should_leave_out_items_that_do_not_count() => _orbsOnly.Saved!.Earned.ShouldEqual(4);
    [Fact] void should_not_guess_what_is_saved_without_a_count() => _uncounted.Saved.ShouldBeNull();

    static PricedItem Priced(string id, double divine) => new(id, id, divine, 1, [], []);
}
