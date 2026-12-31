using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Deaths.Stories;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Deaths.Stories.for_DeathStory;

public class when_a_death_is_followed_by_another_area : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    static readonly Area _hideout = new("HideoutTest", "Test Hideout", 0, 1, AreaKind.Hideout);
    DeathStory[] _deaths = null!;

    void Because() => _deaths =
    [
        .. DeathStory.Build(
            [
                Stay(_map, 1, 0, died: true), Stay(_map, 1, 5, died: true), Stay(_hideout, 9, 10), Stay(_map, 1, 12, died: true),
                Stay(_hideout, 9, 17), Stay(_map, 2, 20, died: true)
            ],
            []).OrderBy(death => death.At)
    ];

    // The player leaves, or is last seen, the moment they die.
    static Visit Stay(Area area, long instance, int from, bool died = false) => new(
        PlaySessionId.For(_start), area, 80, instance, _start.AddMinutes(from), _start.AddMinutes(from + 2), "Wayfarer", false, 80,
        died ? [_start.AddMinutes(from + 2)] : [], [], []);

    [Fact] void should_tell_what_the_player_did_next() => _deaths.Select(death => death.Next).ShouldEqual([NextStep.WentBackIn, NextStep.WentToSafety, NextStep.WentToSafety, NextStep.Unknown]);
    [Fact] void should_not_take_a_new_copy_of_the_map_for_going_back() => _deaths.Select(death => death.BackAfterSeconds).ShouldEqual([3 * 60, 5 * 60, null, null]);
}
