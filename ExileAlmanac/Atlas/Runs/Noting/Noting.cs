namespace ExileAlmanac.Atlas.Runs.Noting;

/// <summary>Notes what a map gave. Noting again replaces the earlier note.</summary>
/// <param name="RunId">The run.</param>
/// <param name="YieldDivine">What it gave, in Divine Orbs.</param>
/// <param name="Note">Anything worth remembering.</param>
[Command]
public record NoteRun(MapRunId RunId, double YieldDivine, string Note)
{
    public RunNoted Handle(TimeProvider clock) => new(YieldDivine, Note.Trim(), clock.GetUtcNow());
}

public class NoteRunValidator : CommandValidator<NoteRun>
{
    public NoteRunValidator()
    {
        RuleFor(command => command.RunId).NotNull();
        RuleFor(command => command.YieldDivine).GreaterThanOrEqualTo(0).WithMessage("A yield cannot be below zero.");
        RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

[EventType("run-noted")]
public record RunNoted(double YieldDivine, string Note, DateTimeOffset NotedAt);
