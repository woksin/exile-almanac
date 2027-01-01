using Cratis.Monads;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Follow.Following;
using ExileAlmanac.Builds.Follow.Leaving;
using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Specs.Builds.Follow;

public class when_replacing_a_guide : Specification
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    void should_only_leave_the_guide_the_player_confirmed(bool claimed, bool confirmed, bool accepted)
    {
        var current = new FollowedBuild("Wayfarer", Guid.NewGuid(), "First", PobCode.ReadGuide(PobExport.Code()).Guide!, "", null);
        var command = new FollowBuild("Wayfarer", " Another ", PobExport.Code(), " From a friend ", confirmed ? current.Revision : Guid.NewGuid());
        var result = command.Handle(current, claimed ? new ClaimedCharacter("Wayfarer", false) : null);

        result.IsSuccess.ShouldEqual(accepted);
        if (accepted)
        {
            result.TryGetResult(out var events);
            var facts = events!.Select(entry => entry.Event).ToArray();
            facts.Select(fact => fact.GetType()).ShouldEqual([typeof(BuildLeft), typeof(BuildFollowed)]);
            var guide = (BuildFollowed)facts[1];
            (guide.Name, guide.Note).ShouldEqual(("Another", "From a friend"));
        }
    }
}
