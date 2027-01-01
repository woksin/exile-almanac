namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class when_one_stash_count_has_been_saved : almanac_with_counts
{
    void Establish() => CountIn(League, Count(0, 10));

    Task Because() => ReadHours();

    [Fact] void should_not_have_a_stretch_yet() => _reports.ShouldBeEmpty();
}
