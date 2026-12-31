using Cratis.Arc.Commands;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.PassiveClicks;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Journal.LogFile.Following;

/// <summary>How following the log is going.</summary>
public enum LogState
{
    NotChosen = 0,
    Following = 1,
    Missing = 2,
    Unreadable = 3
}

/// <summary>What the almanac knows about the logs it has read since it started.</summary>
/// <param name="State">How following is going.</param>
/// <param name="Path">The followed path, or empty.</param>
/// <param name="ReadAt">When new lines were last read.</param>
/// <param name="Names">Every name the logs mention.</param>
public record LogStatus(LogState State, string Path, DateTimeOffset? ReadAt, MentionedName[] Names)
{
    /// <summary>Gets the check for the file being followed.</summary>
    public LogCheck? FollowedCheck { get; init; }

    /// <summary>Gets the check for the last uploaded file.</summary>
    public LogCheck? ImportedCheck { get; init; }

    public string? DeathWording { get; init; }

    public DeathLineCandidate[] DeathCandidates { get; init; } = [];
}

/// <summary>
/// Holds the logs read since the application started and records what they say. Names stay in memory only, so a party
/// member's name is never stored unless the player claims it.
/// </summary>
public sealed class LogLibrary(IServiceScopeFactory scopes, TimeProvider clock, ILogger<LogLibrary> logger) : IDisposable
{
    static readonly TimeSpan _quietBeforeEnd = TimeSpan.FromMinutes(15);
    readonly SemaphoreSlim _recording = new(1, 1);
    readonly Lock _statusChanges = new();
    readonly BehaviorSubject<LogStatus> _status = new(new(LogState.NotChosen, string.Empty, null, []));
    LogReader? _followed;
    LogReader? _imported;
    HashSet<string> _own = new(StringComparer.Ordinal);
    KnownDeathLine? _deathLine;

    /// <summary>Gets the status, again after every change.</summary>
    public IObservable<LogStatus> Status => _status;

    /// <summary>Takes in the log being followed and records what is new.</summary>
    /// <param name="reader">The reader, after it read new lines.</param>
    /// <param name="path">The followed path.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Follow(LogReader reader, string path, CancellationToken cancellationToken)
    {
        _followed = reader;
        await Record(reader, null, cancellationToken);
        Publish(status => WithChecks(status with { State = LogState.Following, Path = path, ReadAt = clock.GetUtcNow() }, reader));
    }

    /// <summary>Takes in a log handed over by the player and records it.</summary>
    /// <param name="reader">The reader, after it read the whole log.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Import(LogReader reader, CancellationToken cancellationToken)
    {
        _imported = reader;
        await Record(reader, null, cancellationToken);
        Publish(status => WithChecks(status));
    }

    /// <summary>Goes through the logs again after a name was claimed, to add what was left out about it.</summary>
    /// <param name="claimed">The name, which the stored claims may not include yet.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    public async Task RecordClaimed(string claimed, CancellationToken cancellationToken)
    {
        foreach (var reader in Readers())
            await Record(reader, claimed, cancellationToken);
        Publish(status => WithChecks(status));
    }

    internal bool HasDeathCandidate(string wording) => _status.Value.DeathCandidates.Any(candidate => candidate.Wording == wording);

    internal async Task ReviewDeathLine(KnownDeathLine? choice, bool changed, CancellationToken cancellationToken)
    {
        bool claimsChanged;
        await _recording.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
            var pipeline = scope.ServiceProvider.GetRequiredService<ICommandPipeline>();
            var own = await ReadClaims(models);
            claimsChanged = !_own.SetEquals(own);
            _own = own;
            foreach (var session in await models.GetInstances<Sessions.Listing.PlaySession>())
            {
                if (session.DeathLineId is not { } earlier || earlier == choice?.LineId)
                    continue;
                var result = await pipeline.Execute(new TakeBackRecognisedDeaths(session.Id, earlier), cancellationToken: cancellationToken);
                if (!result.IsSuccess)
                    throw new InvalidOperationException("The recognised deaths could not be taken back.");
            }
            _deathLine = choice;
        }
        finally
        {
            _recording.Release();
        }

        // Uploads have no path to re-open. Replay the entire in-memory sequence of eligible notices instead.
        if (changed && _imported is { } imported)
            await Record(imported, null, cancellationToken);
        if (changed || claimsChanged)
            Publish(status => WithChecks(status));
    }

    /// <summary>Reports that the log is not being read.</summary>
    /// <param name="state">Why.</param>
    /// <param name="path">The chosen path, or empty.</param>
    public void Report(LogState state, string path)
    {
        if (state == LogState.NotChosen)
            _followed = null;
        Publish(status => status.State == state && status.Path == path ? status : WithChecks(status with
        {
            State = state, Path = path, FollowedCheck = path != status.Path ? null : status.FollowedCheck
        }));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _recording.Dispose();
        _status.Dispose();
    }

    void Publish(Func<LogStatus, LogStatus> change)
    {
        lock (_statusChanges)
        {
            var current = _status.Value;
            var next = change(current);
            if (next != current)
                _status.OnNext(next);
        }
    }

    IEnumerable<LogReader> Readers() => new[] { _followed, _imported }.OfType<LogReader>();

    LogStatus WithChecks(LogStatus status, LogReader? followed = null) => status with
    {
        Names = Names(),
        FollowedCheck = (followed ?? (status.FollowedCheck is not null ? _followed : null)) is { } reader ? Check(reader) : null,
        ImportedCheck = _imported is { } imported ? Check(imported) : null,
        DeathWording = _deathLine?.Wording,
        DeathCandidates = _deathLine?.Wording is null ? Candidates() : []
    };

    LogCheck Check(LogReader reader) => _deathLine?.Wording is { } wording
        ? reader.CheckIncluding(reader.RecognisedDeaths(wording, _own)) : reader.Check;

    DeathLineCandidate[] Candidates() =>
        [.. Readers().SelectMany(reader => reader.DeathCandidates(_own)).GroupBy(candidate => candidate.Wording, StringComparer.Ordinal)
            .Select(group => new { group.Key, Notices = group.Select(candidate => candidate.Notice).DistinctBy(notice => (notice.Name, notice.At)).ToArray() })
            .Where(group => group.Notices.Length > 1)
            .OrderByDescending(group => group.Notices.Length).ThenByDescending(group => group.Notices.Max(notice => notice.At))
            .ThenBy(group => group.Key, StringComparer.Ordinal).Take(5)
            .Select(group =>
            {
                var last = group.Notices.MaxBy(notice => notice.At)!;
                return new DeathLineCandidate(group.Key, group.Notices.Length, last.At, last.AreaCode.Length == 0 ? string.Empty : AreaCatalog.Find(last.AreaCode).Name);
            })];

    MentionedName[] Names() =>
        [.. Readers().SelectMany(reader => reader.Names)
            .GroupBy(name => name.Name, StringComparer.Ordinal).Select(same => same.MaxBy(name => name.LastSeenAt)!)
            .OrderByDescending(name => name.Mentions).ThenBy(name => name.Name, StringComparer.Ordinal)];

    static async Task<HashSet<string>> ReadClaims(IReadModels models) =>
        (await models.GetInstances<ClaimedCharacter>()).Where(claim => !claim.Released).Select(claim => claim.Id.Value).ToHashSet(StringComparer.Ordinal);

    async Task Record(LogReader reader, string? claimed, CancellationToken cancellationToken)
    {
        await _recording.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
            var pipeline = scope.ServiceProvider.GetRequiredService<ICommandPipeline>();
            var own = await ReadClaims(models);
            if (claimed is not null)
                own.Add(claimed);
            _own = own;

            var line = await DeathLineChoice.Current(models);
            var deaths = (line?.Wording is { } wording ? reader.RecognisedDeaths(wording, own) : []).ToLookup(notice => notice.StartedAt);
            var recorded = (await models.GetInstances<Sessions.Listing.PlaySession>()).ToDictionary(session => session.Id.Value);
            var clicked = (await models.GetInstances<SessionPassiveClicks>()).ToDictionary(session => session.Id.Value);
            foreach (var session in reader.Sessions)
            {
                var id = PlaySessionId.For(session.StartedAt);
                var known = recorded.GetValueOrDefault(id.Value);
                PlayEntry[] entries =
                [
                    .. session.Entries.Where(entry => entry.Kind == PlayEntryKind.Area || entry.Subject.Length == 0 || own.Contains(entry.Subject))
                        .Where(entry => known?.HasNative(entry) is not true)
                ];
                PlayEntry[] learned = [.. deaths[session.StartedAt].Select(notice => new PlayEntry(PlayEntryKind.Death, notice.At, notice.Name))
                    .Where(death => known?.HasNative(death) is not true && (known?.DeathLineId != line?.LineId || known?.RecognisedDeaths.Contains(death) is not true)).Distinct()];
                // The line names nobody. The client only writes the player's own clicks, so they wait until a character is claimed.
                PassiveClick[] clicks = own.Count == 0 ? [] : SessionPassiveClicks.NewOf(session.PassiveClicks, clicked.GetValueOrDefault(id.Value));
                var over = !session.IsLast || clock.GetUtcNow() - session.LastSeenAt > _quietBeforeEnd;
                DateTimeOffset? ended = over && known?.EndedAt != session.LastSeenAt ? session.LastSeenAt : null;
                if (entries.Length == 0 && learned.Length == 0 && clicks.Length == 0 && ended is null)
                    continue;

                var result = await pipeline.Execute(new RecordPlay(id, session.StartedAt, entries, ended)
                {
                    DeathLineId = line?.LineId, RecognisedDeaths = learned, PassiveClicks = session.PassiveClicks is { Count: > 0 } all && clicks.Length > 0 ? [.. all] : []
                }, cancellationToken: cancellationToken);
                if (!result.IsSuccess)
                    LogLibraryMessages.SessionNotRecorded(logger, session.StartedAt);
            }
        }
        finally
        {
            _recording.Release();
        }
    }
}

internal static partial class LogLibraryMessages
{
    [LoggerMessage(LogLevel.Warning, "The play session that started {StartedAt} could not be recorded")]
    internal static partial void SessionNotRecorded(ILogger logger, DateTimeOffset startedAt);

    [LoggerMessage(LogLevel.Warning, "The game log could not be read; trying again shortly")]
    internal static partial void LogUnreadable(ILogger logger, Exception exception);
}
