using Cratis.Arc.Commands;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions;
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
        Publish(status => status with
        {
            State = LogState.Following, Path = path, ReadAt = clock.GetUtcNow(), Names = Names(), FollowedCheck = reader.Check
        });
    }

    /// <summary>Takes in a log handed over by the player and records it.</summary>
    /// <param name="reader">The reader, after it read the whole log.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    public async Task Import(LogReader reader, CancellationToken cancellationToken)
    {
        _imported = reader;
        await Record(reader, null, cancellationToken);
        Publish(status => status with { Names = Names(), ImportedCheck = reader.Check });
    }

    /// <summary>Goes through the logs again after a name was claimed, to add what was left out about it.</summary>
    /// <param name="claimed">The name, which the stored claims may not include yet.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>Awaitable task.</returns>
    public async Task RecordClaimed(string claimed, CancellationToken cancellationToken)
    {
        foreach (var reader in new[] { _imported, _followed }.OfType<LogReader>())
            await Record(reader, claimed, cancellationToken);
    }

    /// <summary>Reports that the log is not being read.</summary>
    /// <param name="state">Why.</param>
    /// <param name="path">The chosen path, or empty.</param>
    public void Report(LogState state, string path)
    {
        if (state == LogState.NotChosen)
            _followed = null;
        Publish(status => status.State == state && status.Path == path ? status : status with
        {
            State = state, Path = path, Names = Names(), FollowedCheck = path == status.Path ? status.FollowedCheck : null
        });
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

    MentionedName[] Names() =>
        [.. new[] { _followed, _imported }.OfType<LogReader>().SelectMany(reader => reader.Names)
            .GroupBy(name => name.Name, StringComparer.Ordinal).Select(same => same.MaxBy(name => name.LastSeenAt)!)
            .OrderByDescending(name => name.Mentions).ThenBy(name => name.Name, StringComparer.Ordinal)];

    async Task Record(LogReader reader, string? claimed, CancellationToken cancellationToken)
    {
        await _recording.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
            var pipeline = scope.ServiceProvider.GetRequiredService<ICommandPipeline>();
            var own = (await models.GetInstances<ClaimedCharacter>()).Where(claim => !claim.Released).Select(claim => claim.Id.Value).ToHashSet(StringComparer.Ordinal);
            if (claimed is not null)
                own.Add(claimed);

            var recorded = (await models.GetInstances<Sessions.Listing.PlaySession>()).ToDictionary(session => session.Id.Value);
            foreach (var session in reader.Sessions)
            {
                var id = PlaySessionId.For(session.StartedAt);
                var known = recorded.GetValueOrDefault(id.Value);
                PlayEntry[] entries =
                [
                    .. session.Entries.Where(entry => entry.Kind == PlayEntryKind.Area || entry.Subject.Length == 0 || own.Contains(entry.Subject))
                        .Where(entry => known?.Has(entry) is not true)
                ];
                var over = !session.IsLast || clock.GetUtcNow() - session.LastSeenAt > _quietBeforeEnd;
                DateTimeOffset? ended = over && known?.EndedAt != session.LastSeenAt ? session.LastSeenAt : null;
                if (entries.Length == 0 && ended is null)
                    continue;

                var result = await pipeline.Execute(new RecordPlay(id, session.StartedAt, entries, ended), cancellationToken: cancellationToken);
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
