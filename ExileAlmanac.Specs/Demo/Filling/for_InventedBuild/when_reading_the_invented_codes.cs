using ExileAlmanac.Builds;
using ExileAlmanac.Demo.Filling;

namespace ExileAlmanac.Specs.Demo.Filling.for_InventedBuild;

public class when_reading_the_invented_codes : Specification
{
    static readonly int[] _levels = [34, 52, 66, 90];
    List<(int Version, int Level, PobReading Reading)> _read = [];

    void Because() => _read = [.. _levels.SelectMany(level => Enumerable.Range(1, InventedBuild.Versions).Select(version => (version, level, PobCode.Read(InventedBuild.Code(version, level)))))];

    [Fact] void should_read_every_code() => _read.All(read => read.Reading.Problem.Length == 0).ShouldBeTrue();
    [Fact] void should_read_every_item() => _read.All(read => read.Reading.Build!.UnreadItems == 0 && read.Reading.Build.Items.Length > 0).ShouldBeTrue();
    [Fact] void should_not_spend_more_points_than_the_level_gives() =>
        _read.All(read => InventedBuild.Passives(read.Version, read.Level).Distinct().Count() <= read.Level - 1).ShouldBeTrue();
}
