using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Vault.Hours.Reading;
using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Demo.Filling.for_DemoFiller;

public class when_earlier_counts_are_added_to_an_existing_demo : Specification
{
    readonly QueryScenario<PlayedHours> _almanac = new();
    readonly VaultCount _latest = new(DateTimeOffset.UnixEpoch.AddDays(30), [new("orb", "Orb", 10, 1)]);
    PlayedHours _report = null!;

    void Establish() => _almanac.Given.ForEventSource("Invented").Events(
        [new VaultCounted(_latest.Items, _latest.At), .. DemoFiller.EarlierCounts(_latest, _latest.At, (item, _) => item.DivineEach)]);

    async Task Because()
    {
        var result = await _almanac.Perform(nameof(PlayedHours.HoursInLeague), new QueryArguments { ["league"] = "Invented" });
        result.IsSuccess.ShouldBeTrue();
        _report = ((IEnumerable<PlayedHours>)result.Data).Single();
    }

    [Fact] void should_keep_the_original_as_the_latest_and_show_three_stretches() =>
        (_report.Stretches[0].To, _report.Stretches.Length).ShouldEqual((_latest.At, 3));

    void Destroy() => _almanac.Dispose();
}
