using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales;
using ExileAlmanac.Vault.Sales.Offering;
using ExileAlmanac.Vault.Sales.Selling;
using ExileAlmanac.Vault.Sales.Withdrawing;

namespace ExileAlmanac.Specs.Vault.Sales.Selling.for_SellItem;

public class when_the_item_was_withdrawn : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly SaleId _sale = Guid.NewGuid();
    readonly CommandScenario<SellItem> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_sale).Events(
        new ItemOffered("League", ItemText.Parse("Item Class: Rings\nRarity: Rare\nDoom Whorl\nSapphire Ring")!, 2, _at), new ItemWithdrawn(_at.AddHours(1)));

    async Task Because() => _result = await _scenario.Execute(new(_sale, 2));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
