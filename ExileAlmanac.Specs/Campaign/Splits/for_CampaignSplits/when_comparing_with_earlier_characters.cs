using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Campaign.Splits;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Campaign.Splits.for_CampaignSplits;

public class when_comparing_with_earlier_characters : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _first = new("G1_1", "First", 1, 1, AreaKind.Campaign);
    static readonly Area _second = new("G1_2", "Second", 1, 2, AreaKind.Campaign);
    static readonly Area _third = new("G2_1", "Third", 2, 15, AreaKind.Campaign);
    static readonly Area _map = new("MapTest", "Test Map", 0, 65, AreaKind.Map);
    CampaignSplits[] _all = null!;
    CampaignSplits _splits = null!;

    void Because()
    {
        _all =
        [
            .. CampaignSplits.Build(
                [
                    .. Play("Slow", 0, (_first, 10, 0), (_second, 20, 0), (_third, 30, 0), (_map, 5, 0)),
                    .. Play("Quick", 1, (_first, 12, 0), (_second, 8, 1), (_third, 20, 0), (_map, 5, 0)),
                    .. Play("GaveUp", 2, (_first, 5, 0), (_second, 1, 0)),
                    .. Play("Current", 3, (_first, 11, 0), (_second, 10, 0), (_third, 2, 0))
                ],
                [])
        ];
        _splits = _all[0];
    }

    static IEnumerable<Visit> Play(string character, int day, params (Area Area, int Minutes, int Deaths)[] stays)
    {
        var at = _start.AddDays(day);
        foreach (var (area, minutes, deaths) in stays)
        {
            yield return new(PlaySessionId.For(_start.AddDays(day)), area, area.Level, 1, at, at.AddMinutes(minutes), character, false, 10, [.. Enumerable.Repeat(at, deaths)], [], []);
            at = at.AddMinutes(minutes);
        }
    }

    [Fact] void should_show_the_newest_first() => _splits.Id.ShouldEqual("Current");
    [Fact] void should_compare_with_the_fastest_to_reach_maps() => (_splits.BestCharacter, _splits.BestComplete, _splits.EarlierCharacters).ShouldEqual(("Quick", true, 3));
    [Fact] void should_add_up_time_gained_and_lost() => _splits.Areas.Select(area => (area.ChangeSeconds, area.RunningSeconds)).ShouldEqual([(-60, -60), (120, 60), (null, null)]);
    [Fact] void should_not_compare_an_area_that_may_not_be_over() => _splits.Areas[2].Standing.ShouldEqual(TimeStanding.Unfinished);
    [Fact] void should_leave_unfinished_areas_out_of_the_middle_time() => _splits.Areas.Select(area => area.MedianSeconds).ShouldEqual([10 * 60, 14 * 60, 25 * 60]);
    [Fact] void should_not_let_a_death_be_a_best_part() => _splits.Areas.Select(area => area.FastestSeconds).ShouldEqual([5 * 60, 10 * 60, 20 * 60]);
    [Fact] void should_sum_the_best_parts_of_the_areas_done() => (_splits.Parts, _splits.PartsSeconds, _splits.FastestPartsSeconds).ShouldEqual((2, 21 * 60, 15 * 60));
    [Fact] void should_only_compare_whole_acts() => _splits.Acts.Select(act => (act.Complete, act.BestSeconds)).ShouldEqual([(true, 20 * 60), (false, 20 * 60)]);
    [Fact] void should_have_nothing_to_compare_the_first_character_with() => (_all[^1].EarlierCharacters, _all[^1].BestCharacter).ShouldEqual((0, string.Empty));
}
