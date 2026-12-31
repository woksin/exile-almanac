using ExileAlmanac.Demo;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Keeping.Restoring;

namespace ExileAlmanac.Journal.LogFile.Choosing;

/// <summary>Identifies the one log the almanac follows on this machine.</summary>
/// <param name="Value">The underlying identifier.</param>
public record LogFileId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>The log on this machine.</summary>
    public static readonly LogFileId ThisMachine = new("this-machine");
}

/// <summary>Chooses the game log to follow. The almanac only ever reads it.</summary>
/// <param name="Path">The full path to <c>Client.txt</c>.</param>
[Command]
public record ChooseLogFile(string Path) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => LogFileId.ThisMachine;

    public IEnumerable<object> Handle(ChosenLogFile? chosen) =>
        chosen?.Path == Path.Trim() ? [] : [new LogFileChosen(Path.Trim())];
}

public class ChooseLogFileValidator : CommandValidator<ChooseLogFile>
{
    public ChooseLogFileValidator(DemoMode demo) =>
        RuleFor(command => command.Path)
            .Cascade(FluentValidation.CascadeMode.Stop)
            .NotEmpty().WithMessage("Paste the full path to Client.txt.")
            .MaximumLength(1024)
            .Must(path => !demo.On || InventedLogFile.MomentOf(path.Trim()) is not null).WithMessage(DemoMode.Refusal)
            .Must(path => System.IO.Path.IsPathFullyQualified(path.Trim())).WithMessage("Paste the full path, starting from the drive or root folder.")
            .Must(path => string.Equals(System.IO.Path.GetFileName(path.Trim()), "Client.txt", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Choose the game's Client.txt.")
            .Must(path => File.Exists(path.Trim())).WithMessage("There is no Client.txt at that path on this machine.");
}

[EventType("log-file-chosen")]
public record LogFileChosen(string Path);

/// <summary>The log being followed.</summary>
/// <param name="Id">Always this machine.</param>
/// <param name="Path">The full path, or empty after following stopped.</param>
[ReadModel]
public record ChosenLogFile(string Id, string Path)
{
    public static ChosenLogFile Reduce(LogFileChosen chosen, ChosenLogFile? current, EventContext context) =>
        new(context.EventSourceId.Value, RestoredHistory.Contains(context) ? string.Empty : chosen.Path);

    public static ChosenLogFile? Reduce(Forgetting.LogFileForgotten forgotten, ChosenLogFile? current) =>
        current is null ? null : current with { Path = string.Empty };
}
