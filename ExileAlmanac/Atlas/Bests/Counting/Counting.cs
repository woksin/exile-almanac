namespace ExileAlmanac.Atlas.Bests.Counting;

/// <summary>Counts a time towards the player's bests, also one the almanac would have left out.</summary>
/// <param name="TimedRunId">The run.</param>
[Command]
public record CountTime(TimedRunId TimedRunId)
{
    public RunTimeCounted Handle(TimeProvider clock) => new(clock.GetUtcNow());
}

public class CountTimeValidator : CommandValidator<CountTime>
{
    public CountTimeValidator() => RuleFor(command => command.TimedRunId).NotNull();
}

[EventType("run-time-counted")]
public record RunTimeCounted(DateTimeOffset CountedAt);
