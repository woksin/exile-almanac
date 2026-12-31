using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.for_Timeline;

public class when_building_visits : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    Visit[] _visits = null!;

    void Because() => _visits = Timeline.Build(
        [
            Session(TimeSpan.FromDays(1), new PlayEntry(PlayEntryKind.Area, _start.AddDays(1), "G1_2", Number: 2)),
            Session(
                TimeSpan.Zero,
                new(PlayEntryKind.Area, _start, "G1_1", Number: 1),
                new(PlayEntryKind.Area, _start.AddMinutes(5), "G1_town", Number: 1),
                new(PlayEntryKind.Death, _start.AddMinutes(6), "Stranger"),
                new(PlayEntryKind.Level, _start.AddMinutes(7), "Wayfarer", "Monk", 2))
        ],
        [new("Wayfarer", false), new("Stranger", true)]);

    static PlaySession Session(TimeSpan later, params PlayEntry[] entries) =>
        new(PlaySessionId.For(_start + later), _start + later, _start + later + TimeSpan.FromMinutes(10), entries);

    [Fact] void should_order_them_by_time() => _visits.Select(visit => visit.Area.Code).ShouldEqual(["G1_1", "G1_town", "G1_2"]);
    [Fact] void should_end_a_visit_when_the_next_begins() => _visits[0].Duration.ShouldEqual(TimeSpan.FromMinutes(5));
    [Fact] void should_give_visits_before_the_first_mention_to_the_character_named_next() => _visits[0].Character.ShouldEqual("Wayfarer");
    [Fact] void should_not_count_a_released_character() => _visits[1].Deaths.ShouldBeEmpty();
    [Fact] void should_assume_the_previous_character_when_nobody_is_named() => (_visits[2].Character, _visits[2].CharacterAssumed).ShouldEqual(("Wayfarer", true));
    [Fact] void should_carry_the_level_into_the_next_session() => _visits[2].CharacterLevel.ShouldEqual(2);
}
