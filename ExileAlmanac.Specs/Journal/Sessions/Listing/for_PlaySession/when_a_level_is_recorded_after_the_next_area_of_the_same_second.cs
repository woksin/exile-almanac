using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.Listing.for_PlaySession;

public class when_a_level_is_recorded_after_the_next_area_of_the_same_second : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _left = _start.AddMinutes(5);
    PlaySession? _session = new(PlaySessionId.For(_start), _start, null, []);

    // A claim is often made after the areas were recorded, so its levels arrive last.
    void Because()
    {
        _session = PlaySession.Reduce(new AreaEntered("MapForge", 70, 7, _start), _session);
        _session = PlaySession.Reduce(new AreaEntered("HideoutSummit", 65, 1, _left), _session);
        _session = PlaySession.Reduce(new CharacterLevelReached("Wayfarer", "Monk", 71, _left), _session);
    }

    [Fact] void should_keep_it_with_the_area_being_left() =>
        _session!.Entries.Select(entry => entry.Kind).ShouldEqual([PlayEntryKind.Area, PlayEntryKind.Level, PlayEntryKind.Area]);
}
