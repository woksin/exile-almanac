using Cratis.Arc.Validation;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Monads;
using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Vault.Savings;
using ExileAlmanac.Vault.Savings.Listing;
using ExileAlmanac.Vault.Savings.Starting;

namespace ExileAlmanac.Specs.Vault.Savings.Starting.for_StartSaving;

public class when_starting_a_goal : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly SavingId _id = Guid.NewGuid();
    static readonly Saving _existing = new(_id, "League", string.Empty, "A staff", 1, 40, [], null, SavingState.Underway, _at, null, null);
    readonly EventScenario _prices = new();

    Task Establish() => _prices.Given.ForEventSource(PriceListId.For("League", "Currency")).Events(
        new PricesMoved("League", "Currency", [new("staff", "Staff", 20, 5)], _at));

    void Destroy() => _prices.Dispose();

    [Fact] async Task should_keep_the_price_of_that_moment() => (await Start("staff")).GetResult().DivineEach.ShouldEqual(20);
    [Fact] async Task should_refuse_an_item_without_a_price() => (await Start("sword")).IsSuccess.ShouldBeFalse();
    [Fact] async Task should_refuse_to_count_an_item_without_a_price() => (await Start("staff", null, "sword")).IsSuccess.ShouldBeFalse();
    [Fact] async Task should_refuse_a_goal_that_exists() => (await Start("staff", _existing)).IsSuccess.ShouldBeFalse();

    Task<Result<SavingStarted, ValidationResult>> Start(string item, Saving? existing = null, params string[] only) =>
        new StartSaving(_id, "League", item, 2, string.Empty, 0, only).Handle(existing, _prices.ReadModels, TimeProvider.System);
}
