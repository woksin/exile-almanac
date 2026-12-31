using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Journal.Sessions.Recording;

/// <summary>What the log said happened.</summary>
public enum PlayEntryKind
{
    Unknown = 0,
    Area = 1,
    Level = 2,
    Death = 3,
    Reward = 4
}

/// <summary>One thing the log said happened.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="At">When, on the game machine's clock.</param>
/// <param name="Subject">The area code for an area; otherwise the character, or empty when the log says "you".</param>
/// <param name="Detail">The class for a level, or the reward's text.</param>
/// <param name="Number">The area's or character's level.</param>
/// <param name="Instance">The area's seed, which stays the same when returning to the same instance.</param>
public record PlayEntry(PlayEntryKind Kind, DateTimeOffset At, string Subject, string Detail = "", int Number = 0, long Instance = 0);

/// <summary>
/// Records what happened in one play session. Entries that are already recorded are left out, so reading a log
/// again only adds what is new.
/// </summary>
/// <param name="SessionId">The session.</param>
/// <param name="StartedAt">When the session started.</param>
/// <param name="Entries">What happened, in the log's order.</param>
/// <param name="EndedAt">When the session ended, when that is known.</param>
[Command]
[ProtocolOnly]
public record RecordPlay(PlaySessionId SessionId, DateTimeOffset StartedAt, PlayEntry[] Entries, DateTimeOffset? EndedAt = null)
{
    /// <summary>Gets the wording that was taught, for deaths recognised with it.</summary>
    public Guid? DeathLineId { get; init; }

    /// <summary>Gets any additional deaths recognised with that wording.</summary>
    public PlayEntry[] RecognisedDeaths { get; init; } = [];

    /// <summary>Gets the clicks on the passive tree, in the log's order.</summary>
    public PassiveClick[] PassiveClicks { get; init; } = [];

    public IEnumerable<object> Handle(PlaySession? session, SessionPassiveClicks? clicked)
    {
        var events = new List<object>();
        if (session is null)
            events.Add(new PlaySessionStarted(StartedAt));

        events.AddRange(Entries.Where(entry => session?.HasNative(entry) is not true).Select(ToEvent));
        events.AddRange(SessionPassiveClicks.NewOf(PassiveClicks, clicked).Select(click => click.TakenBack
            ? (object)new PassiveTakenBack(click.PassiveId, click.Name, click.At)
            : new PassivePicked(click.PassiveId, click.Name, click.At)));

        if (DeathLineId is { } lineId)
        {
            if (session?.DeathLineId is { } earlier && earlier != lineId)
                events.Add(new RecognisedDeathsTakenBack(earlier));
            PlayEntry[] newDeaths = [.. RecognisedDeaths.Where(death => !Entries.Contains(death) && session?.HasNative(death) is not true
                && (session?.DeathLineId != lineId || !session.RecognisedDeaths.Contains(death))).Distinct()];
            if (newDeaths.Length > 0)
                events.Add(new DeathsReadFromRecognisedLine(lineId, newDeaths));
        }

        if (EndedAt is { } ended && (session?.EndedAt is not { } known || ended > known))
            events.Add(new PlaySessionEnded(ended));

        return events;
    }

    static object ToEvent(PlayEntry entry) => entry.Kind switch
    {
        PlayEntryKind.Area => new AreaEntered(entry.Subject, entry.Number, entry.Instance, entry.At),
        PlayEntryKind.Level => new CharacterLevelReached(entry.Subject, entry.Detail, entry.Number, entry.At),
        PlayEntryKind.Death => new CharacterSlain(entry.Subject, entry.At),
        _ => new RewardReceived(entry.Subject, entry.Detail, entry.At)
    };
}

public class RecordPlayValidator : CommandValidator<RecordPlay>
{
    public RecordPlayValidator()
    {
        RuleFor(command => command.SessionId).NotNull().NotEqual(PlaySessionId.NotSet);
        RuleFor(command => command.Entries).NotNull();
        RuleFor(command => command.RecognisedDeaths).NotNull();
        RuleFor(command => command.DeathLineId).NotNull().When(command => command.RecognisedDeaths is { Length: > 0 });
        RuleForEach(command => command.RecognisedDeaths).ChildRules(entry =>
        {
            entry.RuleFor(value => value.Kind).Equal(PlayEntryKind.Death);
            entry.RuleFor(value => value.Subject).NotEmpty().MaximumLength(128);
        });
        RuleFor(command => command.PassiveClicks).NotNull();
        RuleForEach(command => command.PassiveClicks).ChildRules(click =>
        {
            click.RuleFor(value => value.PassiveId).NotEmpty().MaximumLength(100);
            click.RuleFor(value => value.Name).NotNull().MaximumLength(200);
        });
        RuleForEach(command => command.Entries).ChildRules(entry =>
        {
            entry.RuleFor(value => value.Kind).IsInEnum().NotEqual(PlayEntryKind.Unknown);
            entry.RuleFor(value => value.Subject).NotNull().MaximumLength(128);
            entry.RuleFor(value => value.Detail).NotNull().MaximumLength(256);
            entry.RuleFor(value => value.Number).InclusiveBetween(0, 100);
        });
    }
}

[EventType("play-session-started")]
public record PlaySessionStarted(DateTimeOffset StartedAt);

[EventType("area-entered")]
public record AreaEntered(string AreaCode, int AreaLevel, long Instance, DateTimeOffset EnteredAt);

[EventType("character-level-reached")]
public record CharacterLevelReached(CharacterName Character, string Class, int Level, DateTimeOffset ReachedAt);

[EventType("character-slain")]
public record CharacterSlain(CharacterName Character, DateTimeOffset SlainAt);

[EventType("reward-received")]
public record RewardReceived(CharacterName Character, string Reward, DateTimeOffset ReceivedAt);

[EventType("play-session-ended")]
public record PlaySessionEnded(DateTimeOffset EndedAt);
