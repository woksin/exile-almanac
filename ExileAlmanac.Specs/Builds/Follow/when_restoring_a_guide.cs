using System.Text;
using System.Text.Json;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Monads;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Follow.Choosing;
using ExileAlmanac.Builds.Follow.Following;
using ExileAlmanac.Builds.Follow.Leaving;
using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Builds.Follow.Renewing;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Keeping.Restoring;

namespace ExileAlmanac.Specs.Builds.Follow;

public class when_restoring_a_guide : Specification
{
    [Fact]
    async Task should_keep_the_guide_choice_through_renewal_and_stop_following_when_left()
    {
        var guide = PobCode.ReadGuide(PobExport.Code()).Guide!;
        var renewed = guide with { Stages = [.. guide.Stages.Reverse()] };
        using var original = new EventScenario();
        EventSourceId character = "Wayfarer";
        await original.EventLog.AppendMany(new EventForEventSourceId[]
        {
            new(character, new BuildFollowed(Guid.NewGuid(), "Into maps", guide, "From a friend")),
            new(character, new StageChosen(1)),
            new(character, new FollowedBuildRenewed(Guid.NewGuid(), renewed)),
            new(character, new BuildLeft())
        });
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var lines = new StringBuilder();
        await foreach (var line in AlmanacExport.Lines(original.EventLog, options, DateTimeOffset.UnixEpoch))
            lines.AppendLine(line);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines.ToString()));
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        var file = (await ReadingExport.Read(input, restore.KnownTypes, options)).GetResult();
        (await restore.Restore(file, CancellationToken.None)).GetResult().ShouldEqual(4);

        var events = (await target.EventLog.GetPage(EventSequencePageRequest.Forward(null, 10))).Events.ToArray();
        var saved = FollowedBuild.Reduce((BuildFollowed)events[0].Content, null, events[0].Context);
        var chosen = FollowedBuild.Reduce((StageChosen)events[1].Content, saved);
        var updated = FollowedBuild.Reduce((FollowedBuildRenewed)events[2].Content, chosen)!;
        (updated.Id.Value, updated.Name, updated.Note).ShouldEqual(("Wayfarer", "Into maps", "From a friend"));
        updated.Chosen.ShouldEqual(chosen!.Chosen);
        FollowedBuild.Reduce((BuildLeft)events[3].Content, updated).ShouldBeNull();
    }
}
