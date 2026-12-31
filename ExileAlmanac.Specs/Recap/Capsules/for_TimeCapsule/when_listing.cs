using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Recap.Capsules;
using ExileAlmanac.Recap.Capsules.Listing;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Capsules.for_TimeCapsule;

public class when_listing : given.a_capsule
{
    TimeCapsule _waiting = null!;
    TimeCapsule _ready = null!;
    TimeCapsule _opened = null!;
    TimeCapsule _priced = null!;

    void Because()
    {
        _waiting = Show(UntilLevel(95));
        _ready = Show(UntilLevel(90));
        _opened = Show(UntilLevel(90), Noon(5));
        _priced = Show(UntilOrbCosts(6));
    }

    [Fact] void should_not_give_the_note_while_sealed() => _waiting.Note.ShouldEqual(string.Empty);
    [Fact] void should_not_give_the_note_before_it_is_opened() => (_ready.Note, _ready.ReadyAt).ShouldEqual((string.Empty, Noon(4)));
    [Fact] void should_not_be_ready_before_what_it_waits_for() => _waiting.ReadyAt.ShouldBeNull();
    [Fact] void should_give_the_note_once_opened() => _opened.Note.ShouldEqual("I will do it");
    [Fact] void should_show_how_things_were_when_sealed() => (_opened.Then.Level, _opened.Then.Maps, _opened.Then.Deaths).ShouldEqual((80, 1, 0));
    [Fact] void should_show_how_things_were_when_opened() => (_opened.Now.Level, _opened.Now.Maps, _opened.Now.Deaths).ShouldEqual((90, 2, 1));
    [Fact] void should_not_count_a_price_from_before_it_was_sealed() => _priced.ReadyAt.ShouldEqual(Noon(3));

    TimeCapsule Show(CapsuleLock seal, DateTimeOffset? openedAt = null) => TimeCapsule.Build(
        [Capsule(seal, openedAt)],
        [Stay(Map, _sealedAt.AddHours(-2), 60, level: 80), Stay(Map, Noon(4), 60, [30], 90), Stay(Map, Noon(6), 60, [30], 91)],
        [new PriceList("League/Currency", "League", "Currency", [new("orb", "Orb", 6, 9, [], [new(_sealedAt.AddDays(-1), 7), new(_sealedAt.AddHours(-1), 4), new(Noon(3), 6)])])],
        [], Noon(7)).Single();
}
