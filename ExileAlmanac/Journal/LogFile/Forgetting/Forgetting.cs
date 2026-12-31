using ExileAlmanac.Journal.LogFile.Choosing;

namespace ExileAlmanac.Journal.LogFile.Forgetting;

/// <summary>Stops following the game log. What was recorded stays.</summary>
[Command]
public record ForgetLogFile : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => LogFileId.ThisMachine;

    public IEnumerable<object> Handle(ChosenLogFile? chosen) => chosen is { Path.Length: > 0 } ? [new LogFileForgotten()] : [];
}

[EventType("log-file-forgotten")]
public record LogFileForgotten;
