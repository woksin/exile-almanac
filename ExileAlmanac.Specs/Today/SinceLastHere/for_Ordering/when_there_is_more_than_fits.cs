using ExileAlmanac.Today.SinceLastHere;

namespace ExileAlmanac.Specs.Today.SinceLastHere.for_Ordering;

public class when_there_is_more_than_fits : Specification
{
    BriefingLine[] _chosen = [];

    static BriefingLine Line(BriefingKind kind, string id) => new(id, kind);

    void Because() => _chosen = Ordering.Choose(
    [
        Line(BriefingKind.OpenCrafts, "crafts"),
        Line(BriefingKind.WatchReached, "watch 1"),
        Line(BriefingKind.WatchReached, "watch 2"),
        Line(BriefingKind.WatchReached, "watch 3"),
        Line(BriefingKind.PriceMoved, "price 1"),
        Line(BriefingKind.PriceMoved, "price 2"),
        Line(BriefingKind.Played, "played"),
        Line(BriefingKind.Worth, "worth"),
    ]);

    [Fact] void should_give_every_kind_its_best_line_before_second_lines() =>
        _chosen.Select(line => line.Id).ShouldEqual(["watch 1", "watch 2", "played", "price 1", "worth", "crafts"]);
}
