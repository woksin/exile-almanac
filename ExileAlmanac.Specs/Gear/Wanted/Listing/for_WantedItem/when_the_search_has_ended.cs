using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Finding;
using ExileAlmanac.Gear.Wanted.GivingUp;
using ExileAlmanac.Gear.Wanted.Wanting;

namespace ExileAlmanac.Specs.Gear.Wanted.Listing.for_WantedItem;

public class when_the_search_has_ended : Specification
{
    const string Ring = "Item Class: Rings\nRarity: Rare\nDoom Whorl\nSapphire Ring\n--------\n+38% to Cold Resistance";
    static readonly ItemWanted _wanted = new(new("Winter ring", "Rings", "", [], 3, ""), DateTimeOffset.UnixEpoch);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    async Task should_not_record_another_item(bool previouslyFound)
    {
        using var scenario = new CommandScenario<FindWantedItem>();
        WishId id = Guid.NewGuid();
        scenario.Given.ForEventSource(id).Events(_wanted, ClosingEvent(previouslyFound));
        var result = await scenario.Execute(new(id, Ring, 2));
        result.IsSuccess.ShouldBeFalse();
        result.ValidationResults.ShouldNotBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    async Task should_not_give_up_again(bool previouslyFound)
    {
        using var scenario = new CommandScenario<GiveUpSearch>();
        WishId id = Guid.NewGuid();
        scenario.Given.ForEventSource(id).Events(_wanted, ClosingEvent(previouslyFound));
        var result = await scenario.Execute(new(id));
        result.IsSuccess.ShouldBeFalse();
        result.ValidationResults.ShouldNotBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static object ClosingEvent(bool found) => found
        ? new WantedItemFound(Ring, 2, _wanted.WantedAt.AddDays(2))
        : new SearchGivenUp(_wanted.WantedAt.AddDays(2));
}
