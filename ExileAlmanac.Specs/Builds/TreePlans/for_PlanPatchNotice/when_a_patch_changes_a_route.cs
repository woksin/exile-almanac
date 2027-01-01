using ExileAlmanac.Builds.PatchChanges;
using ExileAlmanac.Builds.TreePlans.Listing;
using ExileAlmanac.Builds.TreePlans.Progress;

namespace ExileAlmanac.Specs.Builds.TreePlans.for_PlanPatchNotice;

public class when_a_patch_changes_a_route : Specification
{
    static readonly DateTimeOffset _kept = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly TreePlan _plan = new(Guid.NewGuid(), "Wayfarer", "Cold", "Witch", "", 30, [4], [new(4, 40)], [], [new(5, 0)], _kept);

    [Theory]
    [InlineData(4, 5, false, true, true)]
    [InlineData(4, 6, false, true, false)]
    [InlineData(40, 0, true, true, true)]
    [InlineData(6, 0, true, false, false)]
    void should_distinguish_route_cuts_from_other_changes(int number, int lostLink, bool gone, bool changed, bool cut)
    {
        var passive = new PassiveChange(number, "Cold", "Cold", [], [], "Notable", "Notable", false, gone, [],
            lostLink == 0 ? [] : [new(lostLink, "Cold neighbour")]);
        var notices = PlanPatchNotice.SinceKept(_plan, [new("First", "first", _kept, [passive]), new("Later", "later", _kept.AddDays(1), [passive])]);
        notices.Select(notice => (notice.Commit, notice.LostRoutePart)).ShouldEqual(changed ? [("later", cut)] : []);
    }
}
