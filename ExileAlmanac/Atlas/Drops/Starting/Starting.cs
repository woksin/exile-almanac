using ExileAlmanac.Atlas.Drops.Listing;

namespace ExileAlmanac.Atlas.Drops.Starting;

/// <summary>Starts logging drops. Maps opened from now on count in the rates, also those that gave nothing.</summary>
/// <param name="What">What the player means to log.</param>
[Command]
public record StartDropLogging(string What) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => DropLogId.ThisMachine;

    public Result<DropLoggingStarted, ValidationResult> Handle(DropLog? log, TimeProvider clock) => log?.On == true
        ? ValidationResult.Error("You are already logging drops.", [nameof(What)])
        : new DropLoggingStarted(What.Trim(), clock.GetUtcNow());
}

public class StartDropLoggingValidator : CommandValidator<StartDropLogging>
{
    public StartDropLoggingValidator() => RuleFor(command => command.What)
        .NotEmpty().WithMessage("Say what you will log, so you can keep to it.").MaximumLength(200).WithMessage("Use at most 200 characters.");
}

[EventType("drop-logging-started")]
public record DropLoggingStarted(string What, DateTimeOffset StartedAt);
