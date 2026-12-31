using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;

namespace ExileAlmanac.Atlas.Drops.Stopping;

/// <summary>Stops logging drops, now or as of an earlier map when the player forgot to say so.</summary>
/// <param name="LastRunId">The last map whose drops were logged, or empty for now.</param>
[Command]
public record StopDropLogging(string LastRunId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => DropLogId.ThisMachine;

    [Unprotected("A map recorded meanwhile is later than the stop and changes nothing about it.")]
    public async Task<Result<DropLoggingStopped, ValidationResult>> Handle(DropLog? log, IReadModels models, TimeProvider clock)
    {
        if (log is not { On: true })
            return ValidationResult.Error("You are not logging drops.", [nameof(LastRunId)]);
        if (string.IsNullOrEmpty(LastRunId))
            return new DropLoggingStopped(clock.GetUtcNow());

        var run = (await DropBook.Maps(models)).FirstOrDefault(run => run.Id == LastRunId);
        return run is null || run.EndedAt < log.Stretches[^1].StartedAt
            ? ValidationResult.Error("That map is not one you ran while logging.", [nameof(LastRunId)])
            : new DropLoggingStopped(run.EndedAt);
    }
}

[EventType("drop-logging-stopped")]
public record DropLoggingStopped(DateTimeOffset StoppedAt);
