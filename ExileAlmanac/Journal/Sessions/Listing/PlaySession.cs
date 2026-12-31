using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Journal.Sessions.Listing;

/// <summary>Everything recorded about one play session, in the order it happened.</summary>
/// <param name="Id">The session.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="EndedAt">When it ended, once known.</param>
/// <param name="Entries">What happened.</param>
[ReadModel]
public record PlaySession(PlaySessionId Id, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, PlayEntry[] Entries)
{
    /// <summary>Gets the last moment anything is known about.</summary>
    internal DateTimeOffset LastSeenAt =>
        new[] { EndedAt ?? StartedAt, Entries.Length == 0 ? StartedAt : Entries[^1].At }.Max();

    public static PlaySession Reduce(PlaySessionStarted started, PlaySession? current, EventContext context) =>
        current is null ? new(Guid.Parse(context.EventSourceId.Value), started.StartedAt, null, []) : current;

    public static PlaySession? Reduce(AreaEntered entered, PlaySession? current) =>
        current?.With(new(PlayEntryKind.Area, entered.EnteredAt, entered.AreaCode, Number: entered.AreaLevel, Instance: entered.Instance));

    public static PlaySession? Reduce(CharacterLevelReached reached, PlaySession? current) =>
        current?.With(new(PlayEntryKind.Level, reached.ReachedAt, reached.Character.Value, reached.Class, reached.Level));

    public static PlaySession? Reduce(CharacterSlain slain, PlaySession? current) =>
        current?.With(new(PlayEntryKind.Death, slain.SlainAt, slain.Character.Value));

    public static PlaySession? Reduce(RewardReceived received, PlaySession? current) =>
        current?.With(new(PlayEntryKind.Reward, received.ReceivedAt, received.Character.Value, received.Reward));

    public static PlaySession? Reduce(PlaySessionEnded ended, PlaySession? current) =>
        current is null ? null : current with { EndedAt = ended.EndedAt };

    /// <summary>Whether an entry is already recorded. The log's clock has whole seconds, so identical lines are the same fact.</summary>
    /// <param name="entry">The entry to look for.</param>
    /// <returns><see langword="true"/> when it is recorded.</returns>
    internal bool Has(PlayEntry entry) => Entries.Contains(entry);

    // A claim made later adds entries between those already recorded, so keep the log's order here. The log has whole
    // seconds: something that happened in the second an area loaded belongs to the area being left.
    PlaySession With(PlayEntry entry)
    {
        var index = Entries.Length;
        while (index > 0 && (Entries[index - 1].At > entry.At || (index > 1 && entry.Kind != PlayEntryKind.Area && Entries[index - 1].Kind == PlayEntryKind.Area && Entries[index - 1].At == entry.At)))
            index--;
        return this with { Entries = [.. Entries[..index], entry, .. Entries[index..]] };
    }
}
