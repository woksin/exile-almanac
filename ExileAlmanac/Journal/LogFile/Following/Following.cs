using System.Text;
using ExileAlmanac.Journal.Characters.Claiming;
using ExileAlmanac.Journal.LogFile.Choosing;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;
using ExileAlmanac.Keeping.Restoring;

namespace ExileAlmanac.Journal.LogFile.Following;

/// <summary>Follows the chosen log for as long as the application runs.</summary>
public sealed class LogFollower(LogLibrary library, IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, ILogger<LogFollower> logger) : BackgroundService
{
    static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);
    string _path = string.Empty;
    LogReader _reader = new(TimeZoneInfo.Local);
    long _offset;
    string _partial = string.Empty;
    DateTimeOffset _lastRecorded;
    Guid? _deathLineId;
    string? _deathWording;
    DateTimeOffset _lastDeathReview;

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            using var timer = new PeriodicTimer(_interval);
            do
            {
                try
                {
                    await Check(stoppingToken);
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                {
                    LogLibraryMessages.LogUnreadable(logger, error);
                    library.Report(LogState.Unreadable, _path);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    async Task Check(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var chosen = await models.GetInstanceById<ChosenLogFile>(LogFileId.ThisMachine.Value);
        var path = chosen?.Path ?? string.Empty;
        var deathLine = await DeathLineChoice.Current(models);
        var changed = _lastDeathReview == default || _deathLineId != deathLine?.LineId;
        if (changed || DateTimeOffset.UtcNow - _lastDeathReview > TimeSpan.FromMinutes(1))
        {
            await library.ReviewDeathLine(deathLine, changed, cancellationToken);
            _lastDeathReview = DateTimeOffset.UtcNow;
        }
        if (changed || path != _path)
        {
            _deathLineId = deathLine?.LineId;
            _deathWording = deathLine?.Wording;
            Restart(path);
        }
        if (path.Length == 0)
        {
            library.Report(LogState.NotChosen, path);
            return;
        }
        if (!File.Exists(path))
        {
            library.Report(LogState.Missing, path);
            return;
        }

        // Looking again every minute lets a session end once the game has been quiet long enough.
        if (await ReadNew(path, cancellationToken) || DateTimeOffset.UtcNow - _lastRecorded > TimeSpan.FromMinutes(1))
        {
            await library.Follow(_reader, path, cancellationToken);
            _lastRecorded = DateTimeOffset.UtcNow;
        }
    }

    void Restart(string path)
    {
        _path = path;
        _reader = new(TimeZoneInfo.Local, _deathWording);
        _offset = 0;
        _partial = string.Empty;
        _lastRecorded = default;
    }

    async Task<bool> ReadNew(string path, CancellationToken cancellationToken)
    {
        // The game keeps the file open for writing, so share everything and never lock it.
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length < _offset)
            Restart(path);
        if (file.Length == _offset)
            return false;

        file.Seek(_offset, SeekOrigin.Begin);
        var buffer = new byte[1 << 20];
        var decoder = Encoding.UTF8.GetDecoder();
        var text = new char[Encoding.UTF8.GetMaxCharCount(buffer.Length)];
        int read;
        while ((read = await file.ReadAsync(buffer, cancellationToken)) > 0)
        {
            // Stop at the last whole line, so a line the game is still writing is read again next time.
            var whole = Array.LastIndexOf(buffer, (byte)'\n', read - 1, read) + 1;
            var usable = read == buffer.Length || whole > 0 ? (whole > 0 ? whole : read) : 0;
            if (usable == 0)
                break;
            Feed(new string(text, 0, decoder.GetChars(buffer, 0, usable, text, 0)));
            _offset += usable;
            file.Seek(_offset, SeekOrigin.Begin);
        }
        return true;
    }

    void Feed(string chunk)
    {
        var lines = (_partial + chunk).Split('\n');
        foreach (var line in lines[..^1])
            _reader.Read(line.TrimEnd('\r'));
        _partial = lines[^1];
    }
}

/// <summary>Goes back through the logs when a name is claimed.</summary>
public class ClaimedCharacterReactor(LogLibrary library) : IReactor
{
    public Task Claimed(CharacterClaimed claimed, EventContext context) =>
        RestoredHistory.Contains(context) ? Task.CompletedTask : library.RecordClaimed(context.EventSourceId.Value, CancellationToken.None);
}

/// <summary>How reading the game log is going, with the names it mentions.</summary>
[ReadModel]
public record LogFollowing(LogState State, string Path, DateTimeOffset? ReadAt, MentionedName[] Names)
{
    const string MountedLog = "/game/Client.txt";
    static readonly string _timeZone = MachineTimeZone.Name();

    /// <summary>Gets the check for the file being followed.</summary>
    public LogCheck? FollowedCheck { get; init; }

    /// <summary>Gets the check for the last uploaded file.</summary>
    public LogCheck? ImportedCheck { get; init; }

    public string? DeathWording { get; init; }

    public DeathLineCandidate[] DeathCandidates { get; init; } = [];

    /// <summary>Gets the local time zone used to read the log's timestamps.</summary>
    public string TimeZone => _timeZone;

    /// <summary>Gets whether the almanac is running in a container.</summary>
    public bool RunsInContainer => string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets the suggested path when a log is mounted in the container.</summary>
    public string SuggestedPath => RunsInContainer && File.Exists(MountedLog) ? MountedLog : string.Empty;

    /// <summary>The current status.</summary>
    /// <param name="library">The logs read so far.</param>
    /// <returns>The status, again after every change.</returns>
    public static ISubject<LogFollowing> CurrentLogFollowing(LogLibrary library) =>
        library.Status.Select(status => new LogFollowing(status.State, status.Path, status.ReadAt, status.Names)
        {
            FollowedCheck = status.FollowedCheck, ImportedCheck = status.ImportedCheck,
            DeathWording = status.DeathWording, DeathCandidates = status.DeathCandidates
        }).AsLiveQuery();
}
