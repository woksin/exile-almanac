using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Deaths;
using ExileAlmanac.Journal.Deaths.Stories;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Deaths.Stories.for_DeathStory;

public class when_telling_an_evening_with_deaths : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _area = new("G1_4", "Test Grove", 1, 12, AreaKind.Campaign);
    static readonly Area _town = new("G1_town", "Test Town", 1, 1, AreaKind.Town);
    DeathStory[] _deaths = null!;

    void Because() => _deaths =
    [
        .. DeathStory.Build(
            [
                Stay("Elder", _area, 0, 10, [9], []),
                Stay("Wayfarer", _area, 100, 130, [120], [(9, 105), (10, 110)]),
                Stay("Wayfarer", _town, 130, 132, [], []),
                Stay("Wayfarer", _area, 132, 150, [149], [(11, 140)]),
                Stay("Wayfarer", _area, 1000, 1010, [], [(12, 1005)])
            ],
            [new(DeathId.For("Wayfarer", At(149)), "Walked into a pack", "Wait for the flask")]).OrderBy(death => death.At)
    ];

    static DateTimeOffset At(double minutes) => _start.AddMinutes(minutes);

    // Each stay ends ten seconds after its last death, unless the death was long before.
    static Visit Stay(string character, Area area, int from, int to, int[] deaths, (int Level, int At)[] levels) => new(
        PlaySessionId.For(At(from / 100 * 100)), area, 12, 7, At(from), deaths.Contains(to - 1) ? At(to - 1).AddSeconds(10) : At(to), character, false,
        levels.Length > 0 ? levels[^1].Level : 0, [.. deaths.Select(minute => At(minute))], [.. levels.Select(level => new LevelGained(level.Level, "Monk", At(level.At)))], []);

    [Fact] void should_keep_apart_earlier_deaths_of_this_and_other_characters() => _deaths.Select(death => (death.EarlierHere, death.EarlierHereByOthers)).ShouldEqual([(0, 0), (0, 1), (1, 1)]);
    [Fact] void should_give_the_level_at_the_death() => _deaths.Select(death => death.CharacterLevel).ShouldEqual([0, 10, 11]);
    [Fact] void should_only_count_from_a_death_in_the_same_session() => _deaths.Select(death => death.SecondsSinceDeath).ShouldEqual([null, null, 29 * 60]);
    [Fact] void should_know_when_the_player_carried_on_or_stopped() => _deaths.Select(death => death.Next).ShouldEqual([NextStep.StoppedPlaying, NextStep.CarriedOn, NextStep.StoppedPlaying]);
    [Fact] void should_measure_the_next_level_in_time_played() => (_deaths[2].SecondsSinceLevel, _deaths[2].SecondsToNextLevel).ShouldEqual((9 * 60, (5 * 60) + 10));
    [Fact] void should_measure_the_level_before() => _deaths[1].LevelBeforeSeconds.ShouldEqual(5 * 60);
    [Fact] void should_carry_what_the_player_wrote() => (_deaths[1].Cause, _deaths[2].Cause).ShouldEqual((string.Empty, "Walked into a pack"));
}
