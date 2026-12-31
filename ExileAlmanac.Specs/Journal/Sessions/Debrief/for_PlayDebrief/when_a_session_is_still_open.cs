using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Debrief;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.Debrief.for_PlayDebrief;

public class when_a_session_is_still_open : Specification
{
    static readonly DateTimeOffset _start = new(new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Local));
    readonly QueryScenario<PlayDebrief> _almanac = new();
    readonly PlaySessionId _id = PlaySessionId.For(_start);
    PlayDebrief _note = null!;

    void Establish()
    {
        for (var day = 3; day > 0; day--)
        {
            var past = _start.AddDays(-day);
            AddSession(PlaySessionId.For(past), past, past.AddMinutes(10), [new(PlayEntryKind.Area, past, "G1_1")]);
        }
        AddSession(_id, _start, null,
            [new(PlayEntryKind.Area, _start, "G1_1"), new(PlayEntryKind.Area, _start.AddHours(1), "G1_2")]);
    }

    async Task Because()
    {
        var result = await _almanac.Perform(nameof(PlayDebrief.DebriefForSession), new QueryArguments { ["sessionId"] = _id.Value.ToString() });
        result.IsSuccess.ShouldBeTrue();
        _note = ((IEnumerable<PlayDebrief>)result.Data).Single();
    }

    [Fact] void should_report_visits_in_order_for_the_requested_session() =>
        _note.Entries.Select(entry => (entry.At, entry.SessionId)).ShouldEqual([(_start, _id.Value), (_start.AddHours(1), _id.Value)]);

    [Fact] void should_not_compare_ongoing_play_time_with_finished_sessions() =>
        (_note.IsPartial, _note.HasPriorPeriods, _note.Seconds, _note.Comparisons.Length).ShouldEqual((true, true, 3600, 0));

    [Fact] void should_not_require_a_market_league_to_debrief_play() =>
        (_note.League, _note.PriceMoves.Length).ShouldEqual((string.Empty, 0));

    void Destroy() => _almanac.Dispose();

    void AddSession(PlaySessionId id, DateTimeOffset at, DateTimeOffset? ended, PlayEntry[] entries) =>
        _almanac.Given.ForEventSource(id.Value.ToString()).ReadModel(new PlaySession(id, at, ended, entries));
}
