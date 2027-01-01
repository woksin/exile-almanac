using ExileAlmanac.Builds.Follow.Choosing;
using ExileAlmanac.Builds.Follow.Following;
using ExileAlmanac.Builds.Follow.Leaving;
using ExileAlmanac.Builds.Follow.Renewing;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Builds.Follow.Listing;

/// <summary>The guide currently followed by a character, with the player's stage choice if any.</summary>
[ReadModel]
public record FollowedBuild(CharacterName Id, Guid Revision, string Name, GuideSheet Guide, string Note, StageChoice? Chosen)
{
    public static FollowedBuild Reduce(BuildFollowed followed, FollowedBuild? current, EventContext context) =>
        new(context.EventSourceId.Value, followed.Revision, followed.Name, followed.Guide, followed.Note, null);

    public static FollowedBuild? Reduce(FollowedBuildRenewed renewed, FollowedBuild? current) =>
        current is null ? null : current with { Revision = renewed.Revision, Guide = renewed.Guide };

    public static FollowedBuild? Reduce(StageChosen chosen, FollowedBuild? current) =>
        current is null ? null : current with { Chosen = chosen.Stage is { } index ? StageChoice.At(current.Guide, index) : null };

    public static FollowedBuild? Reduce(BuildLeft left, FollowedBuild? current) => null;
}

/// <summary>A picked title and its ordinal among stages with that title, so a renewed guide can reorder its stages.</summary>
public record StageChoice(string Title, int Occurrence)
{
    internal static StageChoice At(GuideSheet guide, int index)
    {
        var title = guide.Stages[index].Title;
        return new(title, guide.Stages.Take(index).Count(stage => stage.Title == title));
    }

    internal int Locate(GuideSheet guide)
    {
        var seen = 0;
        return Array.FindIndex(guide.Stages, stage => stage.Title == Title && seen++ == Occurrence);
    }
}
