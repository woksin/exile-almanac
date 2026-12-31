using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Resistances;

namespace ExileAlmanac.Specs.Gear.Resistances.for_ResistanceTotals;

public class when_adding_up_resistances : Specification
{
    static readonly ResistanceNote _sources = new(Items.Start, false, 60, 10, 10, 10, 10);
    static readonly ResistanceNote _panel = new(Items.Start, true, 0, 40, 40, 40, 40);

    [Theory]
    [InlineData(100, 0, 50, 75, 25)]
    [InlineData(125, 0, 75, 75, 0)]
    [InlineData(150, 0, 100, 75, -25)]
    [InlineData(150, 5, 100, 80, -20)]
    [InlineData(150, 40, 100, 90, -10)]
    void should_take_the_penalty_off_and_compare_with_the_maximum(double gear, double extraMaximum, double total, double maximum, double missing)
    {
        var fire = ResistanceTotals.Build([new(GearStat.FireResistance, gear), new(GearStat.MaximumFireResistance, extraMaximum)], _sources, [])[0];
        (fire.Total, fire.Maximum, fire.Missing).ShouldEqual((total, maximum, missing));
    }

    [Fact] void should_not_take_the_penalty_off_chaos() => ResistanceTotals.Build([], _sources, [])[3].Total.ShouldEqual(10);
    [Fact] void should_follow_gear_changed_since_the_panel_was_read() =>
        ResistanceTotals.Build([new(GearStat.FireResistance, 35)], _panel, [new(GearStat.FireResistance, 20)])[0].Total.ShouldEqual(55);
    [Fact] void should_not_know_the_gap_before_the_player_typed_anything() => ResistanceTotals.Build([new(GearStat.FireResistance, 35)], null, [])[0].Missing.ShouldBeNull();
}
