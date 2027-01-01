using ExileAlmanac.Vault.Hours.Reading;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class when_play_includes_a_released_character_and_another_league : almanac_with_counts
{
    void Establish()
    {
        const string other = "Other league";
        Claim(Exile);
        Claim("EarlierExile", released: true);
        CountIn(League, Count(0, 10), Count(4, 12), Count(6, 15));
        CountIn(other, Count(5, 100));
        Map(0, Exile);
        Map(2, "EarlierExile");
        Map(4, Exile);
        var id = Guid.NewGuid();
        Given(id.ToString(), new Sale(id, other, null!, SaleState.Sold, [], 100, _at.AddHours(5)));
    }

    Task Because() => ReadHours();

    CountStretch[] Stretches => _reports.Single().Stretches;

    [Fact] void should_not_count_play_by_the_released_character() =>
        Activity(Stretches[^1]).ShouldEqual((1d, 1, 2d, 2d));

    [Fact] void should_separate_the_selected_leagues_items_from_other_leagues_and_leave_ambiguous_rates_unknown()
    {
        var stretch = Stretches[0];
        (stretch.FromItems, stretch.SoldDivine, stretch.BoughtDivine).ShouldEqual((3d, 0d, null));
        Activity(stretch).ShouldEqual((null, null, null, null));
    }

    static (double?, int?, double?, double?) Activity(CountStretch stretch) => (stretch.Hours, stretch.Maps, stretch.PerHour, stretch.PerMap);
}
