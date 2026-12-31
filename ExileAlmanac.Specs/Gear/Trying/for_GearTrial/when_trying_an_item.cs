using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Trying;
using ExileAlmanac.Gear.Worn;

namespace ExileAlmanac.Specs.Gear.Trying.for_GearTrial;

public class when_trying_an_item : Specification
{
    CharacterGear _gear = null!;
    GearTrial _trial = null!;

    void Establish() => _gear = CharacterGear.Build(
        [
            Items.Kept(Items.Text("Rings", "Old Ring", "+40% to Fire Resistance", "+20 to maximum Life"), Items.Worn(GearSlot.LeftRing, 1)),
            Items.Kept(Items.Text("Boots", "Boots", "+40% to Fire Resistance", "+30% to Cold Resistance"), Items.Worn(GearSlot.Boots, 1))
        ],
        [new("Mira", [new(Items.Start, false, 10, 10, 50, 0, 0)])], [], [new("Mira", false)]).Single();

    void Because() => _trial = GearTrial.Try(_gear, GearSlot.LeftRing, Items.Text("Rings", "New Ring", "+10% to Cold Resistance", "+25 to maximum Life"));

    [Fact] void should_name_what_it_replaces() => (_trial.Item, _trial.Replaces).ShouldEqual(("New Ring", "Old Ring"));
    [Fact] void should_show_every_total_that_changes() => _trial.Stats
        .ShouldEqual([new StatChange(GearStat.FireResistance, 80, 40), new StatChange(GearStat.ColdResistance, 30, 40), new StatChange(GearStat.Life, 20, 25)]);
    [Fact] void should_warn_only_of_a_resistance_that_falls_below_its_maximum() => _trial.Resistances.Where(change => change.FallsBelowMaximum).Select(change => (change.After.Element, change.After.Missing))
        .ShouldEqual([(GearStat.FireResistance, (double?)35)]);
    [Fact] void should_find_other_pieces_with_resistance_to_spare() => _trial.Spare.ShouldEqual([new SpareResistance(GearSlot.Boots, "Boots", GearStat.ColdResistance, 30, 5)]);

    [Theory]
    [InlineData("Boots")]
    [InlineData("Life Flasks")]
    [InlineData("A Class From The Future")]
    void should_refuse_an_item_that_does_not_go_there(string itemClass) => GearTrial.Try(_gear, GearSlot.LeftRing, Items.Text(itemClass, "Thing")).Problem.ShouldNotEqual(string.Empty);
}
