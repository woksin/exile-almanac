using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.TreePlans.Listing;
using ExileAlmanac.Builds.TreePlans.Progress;

namespace ExileAlmanac.Specs.Builds.TreePlans.for_TreePlanProgress;

public class when_versions_were_saved_after_the_plan : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    TreePlan _plan = null!;
    TreePlanProgress _progress = null!;
    TreePlanProgress _untouched = null!;

    void Establish() => _plan = new(Guid.NewGuid(), "Wayfarer", "Cold", "Witch", string.Empty, 72, [4], [new(2, 0), new(3, 30), new(4, 0)], [], [new(1, 0)], _at);

    void Because()
    {
        _progress = TreePlanProgress.Of(_plan, [Version("Wayfarer", 1, 2), Version("Wayfarer", 2, 2, 30), Version("Wayfarer", 3, 2, 30), Version("Wayfarer", -1, 2, 3, 4), Version("Stranger", 1, 2, 3, 4)]);
        _untouched = TreePlanProgress.Of(_plan, [Version("Wayfarer", 1, 9)]);
    }

    [Fact] void should_count_a_passive_by_either_number() => _progress.Taken.ShouldEqual(2);
    [Fact] void should_count_the_whole_route() => _progress.Planned.ShouldEqual(3);
    [Fact] void should_name_the_first_version_that_got_that_far() => _progress.Version.ShouldEqual(3);
    [Fact] void should_name_no_version_when_none_took_any() => _untouched.Version.ShouldEqual(0);

    static BuildVersion Version(string character, int day, params int[] passives) => new(
        Guid.NewGuid(), character, new(80, "Witch", string.Empty, string.Empty, [], [], 0, "1_0", [.. passives.Select(id => new AllocatedPassive(id, 0))], string.Empty, []),
        string.Empty, string.Empty, _at.AddDays(day), _at.AddDays(day));
}
