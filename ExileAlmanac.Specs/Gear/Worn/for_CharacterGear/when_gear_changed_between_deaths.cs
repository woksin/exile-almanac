using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Worn;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Gear.Worn.for_CharacterGear;

public class when_gear_changed_between_deaths : Specification
{
    static readonly Area _jungle = new("G3_1", "Jungle", 3, 33, AreaKind.Campaign);
    CharacterGear _gear = null!;

    void Because() => _gear = CharacterGear.Build(
        [
            Items.Kept(Items.Text("Helmets", "Old Helmet", "+10% to Fire Resistance"), Items.Worn(GearSlot.Helmet, 1)),
            Items.Kept(Items.Text("Boots", "Boots", "+5% to Fire Resistance"), new Wearing("Mira", GearSlot.Boots, Items.Start.AddDays(1).AddMinutes(5), null)),
            Items.Kept(Items.Text("Helmets", "New Helmet", "+30% to Fire Resistance"), Items.Worn(GearSlot.Helmet, 3))
        ],
        [new("Mira", [new(Items.Start.AddDays(2), true, 0, 20, 0, 0, 0)])],
        [Visit(0, 30, 1), Visit(2, 32, 2), Visit(4, 33, 0), Visit(4, 80, 5, "Someone else")],
        [new("Mira", false)]).Single();

    [Fact] void should_show_the_latest_first_and_changes_close_together_as_one() => _gear.History.Select(period => string.Join(", ", period.Changes.Select(change => $"{change.Item}<{change.Before}")))
        .ShouldEqual(["New Helmet<Old Helmet", "Old Helmet<, Boots<", string.Empty]);
    [Fact] void should_put_each_death_with_the_gear_worn_then() => _gear.History.Select(period => period.Deaths.Sum(area => area.Count)).ShouldEqual([0, 2, 1]);
    [Fact] void should_name_where_the_deaths_were() => _gear.History[1].Deaths.Single().ShouldEqual(new DeathsInArea("Jungle", 3, AreaKind.Campaign, 2));
    [Fact] void should_know_the_levels_meanwhile() => _gear.History.Select(period => (period.Level, period.LevelAfter)).ShouldEqual([(32, 33), (30, 32), (0, 30)]);
    [Fact] void should_count_the_time_played_meanwhile() => _gear.History.Select(period => period.PlayedSeconds).ShouldEqual([3600, 3600, 3600]);
    [Fact] void should_carry_the_panel_numbers_over_to_the_new_gear() => _gear.Resistances[0].Total.ShouldEqual(40);

    static Visit Visit(int day, int level, int deaths, string character = "Mira")
    {
        var at = Items.Start.AddDays(day).AddHours(1);
        return new(PlaySessionId.For(at), _jungle, 33, 1, at, at.AddHours(1), character, false, level, [.. Enumerable.Repeat(at.AddMinutes(30), deaths)], [new(level, "Monk", at.AddMinutes(1))], []);
    }
}
