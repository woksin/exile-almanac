using ExileAlmanac.Atlas.Runs;
using ExileAlmanac.Atlas.Waystones.Opened;

namespace ExileAlmanac.Atlas.Waystones.Correcting;

/// <summary>Says which map run a waystone opened. The player's word wins over what the times suggest.</summary>
/// <param name="WaystoneId">The waystone.</param>
/// <param name="RunId">The run.</param>
[Command]
public record CorrectWaystoneRun(OpenedWaystoneId WaystoneId, MapRunId RunId)
{
    public Result<WaystoneRunCorrected, ValidationResult> Handle(OpenedWaystone? waystone, TimeProvider clock) => waystone is not null
        ? new WaystoneRunCorrected(RunId.Value, clock.GetUtcNow())
        : ValidationResult.Error("This waystone was taken back, so it has no map.", [nameof(WaystoneId)]);
}

public class CorrectWaystoneRunValidator : CommandValidator<CorrectWaystoneRun>
{
    public CorrectWaystoneRunValidator() =>
        RuleFor(command => command.RunId).Must(run => !string.IsNullOrWhiteSpace(run?.Value)).WithMessage("Choose a map.");
}

[EventType("waystone-run-corrected")]
public record WaystoneRunCorrected(string RunId, DateTimeOffset CorrectedAt);
