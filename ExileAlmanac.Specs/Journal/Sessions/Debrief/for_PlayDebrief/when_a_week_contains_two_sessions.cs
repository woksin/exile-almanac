using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Debrief;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExileAlmanac.Specs.Journal.Sessions.Debrief.for_PlayDebrief;

public class when_a_week_contains_two_sessions : Specification
{
    static readonly DateTimeOffset _monday = new(new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Local));
    readonly QueryScenario<PlayDebrief> _almanac = new();
    readonly PlaySessionId _first = PlaySessionId.For(_monday);
    readonly PlaySessionId _second = PlaySessionId.For(_monday.AddDays(2));
    PlayDebrief _week = null!;

    void Establish()
    {
        _almanac.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_monday.AddDays(5)));
        _almanac.Given.ForEventSource("Wayfarer").ReadModel(new ClaimedCharacter("Wayfarer", false));
        AddSession(_second, _monday.AddDays(2), 20);
        AddSession(_first, _monday, 10);
        AddSession(PlaySessionId.For(_monday.AddDays(-1)), _monday.AddDays(-1), 30);
    }

    async Task Because()
    {
        var result = await _almanac.Perform(nameof(PlayDebrief.DebriefForWeek), new QueryArguments { ["weekId"] = "2026-12-21", ["league"] = "Standard" });
        result.IsSuccess.ShouldBeTrue();
        _week = ((IEnumerable<PlayDebrief>)result.Data).Single();
    }

    [Fact] void should_include_only_this_weeks_sessions_in_play_order_with_citable_ids() =>
        _week.Entries.Select(entry => entry.SessionId).ShouldEqual([_first.Value, _second.Value]);

    [Fact] void should_have_the_facts_needed_to_export_the_week() =>
        (_week.Date, _week.Characters.Single(), _week.League, _week.Seconds, _week.Deaths).ShouldEqual(("2026-12-21", "Wayfarer", "Standard", 1800, 2));

    [Fact] void should_not_count_an_unfinished_week_as_a_full_week() => _week.IsPartial.ShouldBeTrue();

    void Destroy() => _almanac.Dispose();

    void AddSession(PlaySessionId id, DateTimeOffset at, int minutes) => _almanac.Given.ForEventSource(id.Value.ToString()).ReadModel(new PlaySession(id, at, at.AddMinutes(minutes),
        [new(PlayEntryKind.Area, at, "G1_1"), new(PlayEntryKind.Death, at.AddMinutes(1), "Wayfarer")]));
}
