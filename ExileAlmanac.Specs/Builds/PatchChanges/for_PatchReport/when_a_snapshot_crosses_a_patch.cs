using ExileAlmanac.Builds.PatchChanges;

namespace ExileAlmanac.Specs.Builds.PatchChanges.for_PatchReport;

public class when_a_snapshot_crosses_a_patch : Specification
{
    static readonly DateTimeOffset _saved = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly PassiveChange _stat = new(3, "A", "A", ["+3"], ["+5"], "Notable", "Notable", false, false, [], []);
    PatchReport _report = null!;

    void Because() => _report = PatchCatalog.For(_saved, [new(3, 1), new(3, 2), new(4, 0), new(5, 0)],
    [
        new("First", "first", _saved.AddDays(-1), [_stat]),
        new("Equal", "equal", _saved, [_stat]),
        new("Later", "later", _saved.AddSeconds(1),
        [
            _stat,
            _stat with { Number = 4, IsGone = true, NameAfter = "", StatsAfter = [] },
            _stat with { Number = 5, ConnectionsRemoved = [new(4, "B")] },
            _stat with { Number = 6, IsNew = true, NameBefore = "", StatsBefore = [] }
        ]),
        new("Unrelated", "unrelated", _saved.AddDays(2), [_stat with { Number = 6 }])
    ]);

    [Fact] void should_only_report_patches_published_strictly_after_the_save() => _report.After.Select(patch => patch.Commit).ShouldEqual(["unrelated", "later"]);
    [Fact] void should_keep_earlier_patches_available_to_browse() => _report.Earlier.Select(patch => patch.Commit).ShouldEqual(["equal", "first"]);
    [Fact] void should_report_gone_passives_and_cut_links_before_stat_changes_on_taken_passives() => _report.After[1].Changes.Select(change => change.Number).ShouldEqual([4, 5, 3]);
    [Fact] void should_show_when_a_patch_changed_none_of_the_taken_passives() => _report.After[0].Changes.ShouldBeEmpty();
}
