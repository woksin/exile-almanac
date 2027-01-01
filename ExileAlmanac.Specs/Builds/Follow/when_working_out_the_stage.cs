using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Follow.Progress;
using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Demo.Filling;

namespace ExileAlmanac.Specs.Builds.Follow;

public class when_working_out_the_stage : Specification
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(17, 0)]
    [InlineData(18, 1)]
    [InlineData(63, 1)]
    [InlineData(64, 2)]
    [InlineData(81, 3)]
    [InlineData(120, 3)]
    void should_use_the_first_stage_strictly_ahead_or_the_last(int? count, int? stage) =>
        FollowProgress.WorkOut([new("First", 18, 0), new("Maps", 64, 0), new("Further", 81, 0), new("Another tree", 36, 0)], count).ShouldEqual(stage);

    [Fact] void should_count_main_passives_and_charge_only_the_larger_weapon_set()
    {
        var main = InventedBuild.Route.Take(6).ToArray();
        AllocatedPassive[] taken = [new(InventedBuild.ClassStart, 0), new(InventedBuild.AscendancyStart, 0), new(InventedBuild.Ascended(1)[0], 0),
            new(main[0], 0), new(main[1], 0), new(main[2], 1), new(main[3], 1), new(main[4], 1), new(main[5], 2)];

        CharacterTree.Points(taken).ShouldEqual((5, 0));
    }
}
