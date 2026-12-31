using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Comparing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Builds.Comparing.for_BuildChanges;

public class when_comparing_two_versions : Specification
{
    static readonly WornItem _band = new("Ring 1", Item("Old Band", "+10 to Strength"));
    BuildChanges _changes = null!;

    void Because() => _changes = BuildChanges.Between(
        Sheet(
            [new("Comet", true, [Gem("Comet", 17), Gem("Wide Reach", 1)]), new("Frost Bomb", true, [Gem("Frost Bomb", 9)])],
            [_band, new("Ring 2", Item("Doom Whorl", "+87 to maximum Life", "Adds 1 to 5 Cold Damage", "+5% to Fire Resistance"))],
            [new(1, 0), new(2, 0), new(3, 0)], [new("Life", 1000), new("Mana", 300), new("Spirit", 100)]),
        Sheet(
            [new("Comet", true, [Gem("Comet", 18), Gem("Fast Fall", 1)]), new("Orb", true, [Gem("Orb", 1)])],
            [_band with { Slot = "Ring 2" }, new("Ring 1", Item("Doom Whorl", "+102 to maximum Life", "Adds 2 to 6 Cold Damage"))],
            [new(2, 0), new(3, 1), new(4, 0)], [new("Life", 1200), new("Mana", 300.0000001), new("EnergyShield", 50)]));

    [Fact] void should_tell_groups_that_came_and_went() => _changes.Skills.Select(change => (change.Skill, change.Kind)).ShouldEqual(
        [("Comet", ChangeKind.Changed), ("Orb", ChangeKind.Added), ("Frost Bomb", ChangeKind.Removed)]);
    [Fact] void should_tell_links_that_changed() => (_changes.Skills[0].Added.Single().Name, _changes.Skills[0].Removed.Single().Name).ShouldEqual(("Fast Fall", "Wide Reach"));
    [Fact] void should_tell_a_gem_that_levelled() => (_changes.Skills[0].Changed.Single().Before.Level, _changes.Skills[0].Changed.Single().After.Level).ShouldEqual((17, 18));
    [Fact] void should_not_count_a_ring_moved_to_the_other_hand() => _changes.Items.Select(change => change.After!.Name).ShouldEqual(["Doom Whorl"]);
    [Fact] void should_work_out_differences_only_for_single_numbers() => _changes.Items[0].Lines.ShouldEqual(
    [
        new("+87 to maximum Life", "+102 to maximum Life", 15), new("Adds 1 to 5 Cold Damage", "Adds 2 to 6 Cold Damage", null), new("+5% to Fire Resistance", string.Empty, null)
    ]);
    [Fact] void should_tell_passives_added() => _changes.PassivesAdded.ShouldEqual([4]);
    [Fact] void should_tell_passives_removed() => _changes.PassivesRemoved.ShouldEqual([1]);
    [Fact] void should_tell_passives_moved_to_another_weapon_set() => _changes.PassivesMoved.ShouldEqual([3]);
    [Fact] void should_tell_numbers_that_moved_but_not_rounding() => _changes.Stats.ShouldEqual([new("Life", 1000, 1200), new("EnergyShield", null, 50), new("Spirit", 100, null)]);

    static LinkedGem Gem(string name, int level) => new(name, level, 0, true, false);
    static ItemText Item(string name, params string[] lines) => ItemText.Parse($"Rarity: Rare\n{name}\nSapphire Ring\n--------\n{string.Join('\n', lines)}")!;
    static BuildSheet Sheet(GemGroup[] skills, WornItem[] items, AllocatedPassive[] passives, PobStat[] stats) =>
        new(80, "Witch", string.Empty, "Comet", skills, items, 0, "0_4", passives, string.Empty, stats);
}
