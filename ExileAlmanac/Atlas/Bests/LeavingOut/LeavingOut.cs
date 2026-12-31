namespace ExileAlmanac.Atlas.Bests.LeavingOut;

/// <summary>Leaves a time out of the player's bests, such as a map that was given up.</summary>
/// <param name="TimedRunId">The run.</param>
[Command]
public record LeaveTimeOut(TimedRunId TimedRunId)
{
    public RunTimeLeftOut Handle(TimeProvider clock) => new(clock.GetUtcNow());
}

public class LeaveTimeOutValidator : CommandValidator<LeaveTimeOut>
{
    public LeaveTimeOutValidator() => RuleFor(command => command.TimedRunId).NotNull();
}

[EventType("run-time-left-out")]
public record RunTimeLeftOut(DateTimeOffset LeftOutAt);
