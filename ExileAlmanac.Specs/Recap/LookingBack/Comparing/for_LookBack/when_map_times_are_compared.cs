using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Comparing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Comparing.for_LookBack;

public class when_map_times_are_compared : Specification
{
    static readonly Area _newMap = new("MapNew", "New Map", 0, 80, AreaKind.Map);

    LookBack _longer;
    LookBack _otherMix;
    LookBack _onlyNewMaps;

    void Because()
    {
        _longer = Look((Play.Map, 15), (Play.Map, 15), (_newMap, 50));
        _otherMix = Look((Play.OtherMap, 20), (Play.OtherMap, 20));
        _onlyNewMaps = Look((_newMap, 50), (_newMap, 50));
    }

    [Fact] void should_name_longer_runs_of_the_same_map() => _longer.StandsOut.ShouldEqual(PlayMeasure.MapTime);
    [Fact] void should_compare_with_the_usual_time_in_that_map() => Maps(_longer).Recent.ShouldEqual(1.5);
    [Fact] void should_leave_a_map_without_earlier_runs_out() => _longer.Records.Select(record => record.AreaName).Distinct().ShouldContainOnly("Test Map");
    [Fact] void should_not_take_more_of_a_longer_map_for_a_slower_pace() => Maps(_otherMix).Difference.ShouldEqual(Difference.WithinUsual);
    [Fact] void should_have_nothing_to_compare_with_only_new_maps() => (Maps(_onlyNewMaps).Recent, Maps(_onlyNewMaps).Difference).ShouldEqual((null, Difference.Unknown));

    static MeasuredPlay Maps(LookBack look) => look.Measures.Single(measure => measure.Measure == PlayMeasure.MapTime);

    static LookBack Look(params (Area Map, int Minutes)[] recent)
    {
        Visit[] visits = [.. Evenings.WithMaps(1, 18, (Play.Map, 10), (Play.Map, 10), (Play.OtherMap, 20)), .. Evenings.WithMaps(19, 6, recent)];
        return LookBack.Build(visits, [], DateOnly.FromDateTime(Evenings.Day(19).LocalDateTime), null).Single();
    }
}
