using ExileAlmanac.Builds.Listing;

namespace ExileAlmanac.Builds.Discarding;

/// <summary>Removes a version that was saved by mistake.</summary>
/// <param name="BuildVersionId">The version.</param>
[Command]
public record DiscardBuild(BuildVersionId BuildVersionId)
{
    public Result<BuildDiscarded, ValidationResult> Handle(BuildVersion? version) => version is not null
        ? new BuildDiscarded()
        : ValidationResult.Error("This version was already removed.", [nameof(BuildVersionId)]);
}

[EventType("build-discarded")]
public record BuildDiscarded;
