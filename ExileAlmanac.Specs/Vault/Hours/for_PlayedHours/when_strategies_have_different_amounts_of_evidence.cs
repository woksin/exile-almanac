using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Vault.Hours.Reading;

namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class when_strategies_have_different_amounts_of_evidence : almanac_with_counts
{
    void Establish()
    {
        Claim(Exile);
        CountIn(League, Count(0, 10), Count(2, 12), Count(4, 11), Count(6, 15), Count(8, 17), Count(10, 19));
        for (var hour = 0; hour < 10; hour += 2)
            Map(hour, Exile);
        NameStrategy("Open everything", 0);
        NameStrategy("Go straight on", 6);
        NameStrategy("Short detour", 8.25);
    }

    Task Because() => ReadHours();

    StrategyRange Find(string name) => _reports.Single().StrategyRanges.Single(range => range.Name == name);

    [Fact] void should_give_the_observed_range_including_a_loss_for_three_stretches() =>
        Evidence(Find("Open everything")).ShouldEqual((3, 0, -1d, 4d));

    [Fact] void should_split_hours_when_a_strategy_changes_mid_visit_but_give_the_map_to_its_start() =>
        _reports.Single().Stretches[0].Strategies.Select(share => (share.Name, share.Hours, share.Maps))
            .ShouldEqual([("Short detour", 0.75, 0), ("Go straight on", 0.25, 1)]);

    [Fact] void should_not_count_a_mixed_stretch_towards_a_range() =>
        Evidence(Find("Go straight on")).ShouldEqual((1, 2, null, null));

    static (int, int, double?, double?) Evidence(StrategyRange range) => (range.Stretches, range.MoreCounts, range.Low, range.High);

    void NameStrategy(string name, double hour)
    {
        var id = Guid.NewGuid();
        Given(id.ToString(), new Strategy(id, name, "", _at.AddHours(hour), null));
    }
}
