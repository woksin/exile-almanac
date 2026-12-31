using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Listing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Listing.for_TryProgress;

public class when_following_a_number : Specification
{
    TryProgress _ended;
    TryProgress _justBegun;

    void Because()
    {
        // Half the time in town for ten days, a fifth of it for ten more.
        Visit[] visits = [.. Evenings.WithTown(1, 10, _ => 120), .. Evenings.WithTown(11, 10, _ => 30)];
        _ended = Follow(visits, Evenings.Day(11), Evenings.Day(18));
        _justBegun = Follow(visits, Evenings.Day(18), null);
    }

    [Fact] void should_give_the_number_before() => _ended.Before.Value.ShouldEqual(0.5);
    [Fact] void should_give_the_number_since() => Math.Round(_ended.Since.Value!.Value, 3).ShouldEqual(0.2);
    [Fact] void should_stop_counting_when_it_ended() => _ended.Since.Days.ShouldEqual(7);
    [Fact] void should_not_give_a_number_from_too_few_days() => (_justBegun.Since.Days, _justBegun.Since.Value).ShouldEqual((3, null));

    static TryProgress Follow(Visit[] visits, DateTimeOffset from, DateTimeOffset? until) =>
        TryProgress.Build(visits, [], [new(Guid.NewGuid(), PlayMeasure.TownShare, "Sort the stash on Sundays", from, until)]).Single();
}
