using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Recap.Capsules;
using ExileAlmanac.Recap.Capsules.Sealing;

namespace ExileAlmanac.Specs.Recap.Capsules.for_SealCapsule;

public class when_waiting_for_a_price : given.a_capsule
{
    bool _reached;
    bool _again;
    CapsuleSealed _sealed = null!;

    async Task Establish() => await _events.Given.ForEventSource(PriceListId.For("League", "Currency")).Events(new PricesMoved("League", "Currency", [new("orb", "Orb", 3, 5)], _sealedAt));

    async Task Because()
    {
        var clock = new Clock(_sealedAt.AddDays(1));
        _reached = (await Seal(2).Handle(null, _events.ReadModels, clock)).IsSuccess;
        _sealed = (await Seal(6).Handle(null, _events.ReadModels, clock)).GetResult();
        _again = (await Seal(6).Handle(Capsule(UntilOrbCosts(6)), _events.ReadModels, clock)).IsSuccess;
    }

    [Fact] void should_refuse_a_price_that_is_already_there() => _reached.ShouldBeFalse();
    [Fact] void should_seal_one_that_has_yet_to_come() => (_sealed.Lock.ItemName, _sealed.Lock.Price).ShouldEqual(("Orb", 6));
    [Fact] void should_not_seal_the_same_capsule_twice() => _again.ShouldBeFalse();

    SealCapsule Seal(double price) => new(_id, "Orbs will double", CapsuleKey.Price, null, string.Empty, 0, "League", "orb", PriceDirection.AtLeast, price);
}
