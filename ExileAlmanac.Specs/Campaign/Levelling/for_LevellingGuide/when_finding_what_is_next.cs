using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_LevellingGuide;

public class when_finding_what_is_next : given.two_characters
{
    static string NextAfter(params Area[] way) =>
        Guide(
            Play("Earlier", 0, new(_coast, 10), new(_woods, 10), new(_crypt, 10), new(_vale, 10)),
            Play("Current", 1, [.. way.Select(area => new Stay(area, 5))])).Routes[0].NextCode;

    [Fact] void should_follow_the_earlier_character() => NextAfter(_coast).ShouldEqual(_woods.Code);
    [Fact] void should_carry_on_after_a_skipped_area() => NextAfter(_coast, _crypt).ShouldEqual(_vale.Code);
    [Fact] void should_lead_to_the_skipped_area_after_going_back_before_it() => NextAfter(_coast, _crypt, _coast).ShouldEqual(_woods.Code);
    [Fact] void should_pass_over_areas_already_entered() => NextAfter(_coast, _crypt, _woods).ShouldEqual(_vale.Code);
    [Fact] void should_carry_on_from_the_last_shared_area_when_off_the_way() => NextAfter(_coast, _woods, _cave).ShouldEqual(_crypt.Code);
    [Fact] void should_stay_the_same_in_town() => NextAfter(_coast, _woods, _town).ShouldEqual(_crypt.Code);
    [Fact] void should_have_nothing_after_the_last_area() => NextAfter(_coast, _vale).ShouldEqual(string.Empty);
    [Fact] void should_have_nothing_once_maps_are_reached() => NextAfter(_coast, _map).ShouldEqual(string.Empty);

    [Fact] void should_follow_an_area_that_was_only_just_entered() =>
        Guide(Play("Earlier", 0, new(_coast, 10), new(_woods, 10), new(_crypt, 10)), Play("Current", 1, new(_coast, 5), new(_woods, 0))).Routes[0].NextCode.ShouldEqual(_crypt.Code);
}
