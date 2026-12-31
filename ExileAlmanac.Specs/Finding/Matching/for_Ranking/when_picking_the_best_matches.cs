using ExileAlmanac.Finding.Matching;

namespace ExileAlmanac.Specs.Finding.Matching.for_Ranking;

public class when_picking_the_best_matches : Specification
{
    string[] _names;
    string[] _result;
    string[] _many;

    void Establish() => _names = ["Exalted Orb", "Mirror of Kalandra", "Orb of Alchemy", "Lesser Orb", "Absorbing Ring"];

    void Because()
    {
        _result = [.. Ranking.Best(_names, " orb ", name => [name])];
        _many = [.. Ranking.Best(Enumerable.Repeat("Orb", 20), "orb", name => [name])];
    }

    [Fact] void should_put_starts_with_before_word_starts_before_contains() => _result.ShouldContainOnly("Orb of Alchemy", "Exalted Orb", "Lesser Orb", "Absorbing Ring");
    [Fact] void should_put_the_name_starting_with_the_text_first() => _result[0].ShouldEqual("Orb of Alchemy");
    [Fact] void should_keep_the_given_order_within_a_rank() => _result[1].ShouldEqual("Exalted Orb");
    [Fact] void should_put_a_match_inside_a_word_last() => _result[^1].ShouldEqual("Absorbing Ring");
    [Fact] void should_stop_at_the_limit() => _many.Length.ShouldEqual(Ranking.PerKind);
}
