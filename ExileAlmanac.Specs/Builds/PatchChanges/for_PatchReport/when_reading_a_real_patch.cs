using ExileAlmanac.Builds.PatchChanges;

namespace ExileAlmanac.Specs.Builds.PatchChanges.for_PatchReport;

public class when_reading_a_real_patch : Specification
{
    PassiveChange[] _changes = null!;

    void Because() => _changes = PatchCatalog.Search("1a72b08b", "4776 LIGHTNING penetration");

    [Fact] void should_find_the_old_and_new_stats_by_name_and_number() => _changes.SelectMany(change => change.StatsAfter.Except(change.StatsBefore)).ShouldEqual(["8% increased Lightning Damage"]);
}
