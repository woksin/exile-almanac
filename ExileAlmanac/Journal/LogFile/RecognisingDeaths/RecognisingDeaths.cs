using ExileAlmanac.Journal.LogFile.Choosing;
using ExileAlmanac.Journal.LogFile.Following;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Journal.LogFile.RecognisingDeaths;

/// <summary>Teaches the almanac a death announcement from the log.</summary>
/// <param name="Wording">The part after the character's name.</param>
[Command]
public record RecogniseDeathLine(string Wording) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => LogFileId.ThisMachine;

    public Result<DeathLineRecognised, ValidationResult> Handle(KnownDeathLine? known, LogLibrary library) => known?.LineId is not null
        ? ValidationResult.Error("Take back the current death line before choosing another.", [nameof(Wording)])
        : library.HasDeathCandidate(Wording)
            ? new DeathLineRecognised(Guid.NewGuid(), Wording)
            : ValidationResult.Error("This line is no longer among the choices.", [nameof(Wording)]);
}

public class RecogniseDeathLineValidator : CommandValidator<RecogniseDeathLine>
{
    public RecogniseDeathLineValidator() => RuleFor(command => command.Wording).NotEmpty().MaximumLength(DeathNotices.MaximumWordingLength);
}

/// <summary>Takes back what the player taught the almanac about death announcements.</summary>
[Command]
public record TakeBackDeathLine : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => LogFileId.ThisMachine;

    public IEnumerable<object> Handle(KnownDeathLine? known) => known?.LineId is not null ? [new DeathLineTakenBack()] : [];
}

[EventType("death-line-recognised")]
public record DeathLineRecognised(Guid LineId, string Wording);

[EventType("death-line-taken-back")]
public record DeathLineTakenBack;

/// <summary>The death wording currently taught by the player.</summary>
[ReadModel]
public record KnownDeathLine(string Id, Guid? LineId, string? Wording)
{
    public static KnownDeathLine Reduce(DeathLineRecognised recognised, KnownDeathLine? current, EventContext context) =>
        new(context.EventSourceId.Value, recognised.LineId, recognised.Wording);

    public static KnownDeathLine? Reduce(DeathLineTakenBack takenBack, KnownDeathLine? current) =>
        current is null ? null : current with { LineId = null, Wording = null };
}

internal static class DeathLineChoice
{
    internal static async Task<KnownDeathLine?> Current(IReadModels models) =>
        await models.GetInstanceById<KnownDeathLine>(LogFileId.ThisMachine.Value);
}

/// <summary>A repeated announcement that the player can recognise as a death line.</summary>
public record DeathLineCandidate(string Wording, int Count, DateTimeOffset LastAt, string LastArea);

/// <summary>Removes a session's deaths inferred from wording that was taken back.</summary>
[Command]
[ProtocolOnly]
public record TakeBackRecognisedDeaths(PlaySessionId SessionId, Guid LineId)
{
    public IEnumerable<object> Handle(PlaySession? session) =>
        session?.DeathLineId == LineId ? [new RecognisedDeathsTakenBack(LineId)] : [];
}

[EventType("recognised-deaths-taken-back")]
public record RecognisedDeathsTakenBack(Guid LineId);

[EventType("deaths-read-from-recognised-line")]
public record DeathsReadFromRecognisedLine(Guid LineId, PlayEntry[] Deaths);
