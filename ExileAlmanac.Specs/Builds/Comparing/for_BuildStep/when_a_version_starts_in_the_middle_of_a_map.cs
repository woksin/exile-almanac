using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Comparing;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Builds.Comparing.for_BuildStep;

public class when_a_version_starts_in_the_middle_of_a_map : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    BuildStep[] _steps = null!;

    void Because() => _steps = [.. BuildStep.Build(
        "Wayfarer",
        [Version("Wayfarer", 15), Version("Wayfarer", 40), Version("Stranger", 5)],
        [
            Visit("Wayfarer", AreaKind.Campaign, 0, 10, 1, level: 64),
            Visit("Wayfarer", AreaKind.Map, 10, 30, 2, level: 65, 12, 20),
            Visit("Stranger", AreaKind.Map, 30, 35, 3, level: 90, 31),
            Visit("Wayfarer", AreaKind.Map, 35, 45, 4, level: 66, 44)
        ])];

    [Fact] void should_put_the_newest_first() => _steps.Select(step => step.UsedFrom).ShouldEqual([_start.AddMinutes(40), _start.AddMinutes(15)]);
    [Fact] void should_compare_only_with_a_version_before() => (_steps[1].Changes is null, _steps[0].Changes is null).ShouldEqual((true, false));
    [Fact] void should_split_the_map_between_the_versions() => _steps[1].Before.ShouldEqual(new PlayPeriod(0, 64, 900, 0, 300, 1, 1));
    [Fact] void should_count_play_until_the_next_version() => _steps[1].After.ShouldEqual(new PlayPeriod(64, 65, 1200, 0, 1200, 1, 1));
    [Fact] void should_count_the_same_play_before_the_next_version() => _steps[0].Before.ShouldEqual(_steps[1].After);
    [Fact] void should_count_the_rest_with_the_latest() => _steps[0].After.ShouldEqual(new PlayPeriod(65, 66, 300, 0, 300, 0, 1));

    static BuildVersion Version(string character, int minute) => new(
        Guid.NewGuid(), character, new(65, "Monk", string.Empty, string.Empty, [], [], 0, "0_4", [], string.Empty, []), string.Empty, string.Empty, _start.AddMinutes(minute), _start.AddMinutes(minute));

    static Visit Visit(string character, AreaKind kind, int from, int to, int instance, int level, params int[] deaths) => new(
        PlaySessionId.For(_start), new($"Area{instance}", "Area", 0, 1, kind), 1, instance, _start.AddMinutes(from), _start.AddMinutes(to),
        character, false, level, [.. deaths.Select(minute => _start.AddMinutes(minute))], [new(level, "Monk", _start.AddMinutes(to - 5))], []);
}
